// Lector de VIN con la camara. La libreria se carga solo la primera vez que se usa.
let scanner = null;
let session = 0;

function loadLibrary() {
    if (window.Html5Qrcode) return Promise.resolve();

    return new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = "jslib/html5-qrcode.min.js";
        script.onload = resolve;
        script.onerror = () => { script.remove(); reject(new Error("library")); };
        document.head.appendChild(script);
    });
}

// Algunas etiquetas traen una "I" antes del VIN
function extractVin(text) {
    let value = text.toUpperCase().replace(/[^A-Z0-9]/g, "");
    if (value.length === 18 && value.startsWith("I")) value = value.substring(1);
    return /^[A-HJ-NPR-Z0-9]{17}$/.test(value) ? value : null;
}

export async function start(elementId, dotNet) {
    const current = ++session;
    await loadLibrary();
    if (current !== session) return;

    const formats = window.Html5QrcodeSupportedFormats;
    const reader = new window.Html5Qrcode(elementId, {
        formatsToSupport: [formats.CODE_39, formats.CODE_128, formats.DATA_MATRIX, formats.QR_CODE],
        verbose: false
    });

    let found = false;

    await reader.start(
        { facingMode: "environment" },
        { fps: 10, qrbox: (width, height) => ({ width: Math.floor(width * 0.9), height: Math.floor(height * 0.5) }) },
        text => {
            const vin = extractVin(text);
            if (!vin || found) return;
            found = true;
            dotNet.invokeMethodAsync("OnCode", vin);
        },
        () => { });

    // Se cerro mientras la camara arrancaba
    if (current !== session) {
        await release(reader);
        return;
    }

    scanner = reader;
}

async function release(reader) {
    try {
        await reader.stop();
        reader.clear();
    } catch {
    }
}

export async function stop() {
    session++;
    if (!scanner) return;

    const reader = scanner;
    scanner = null;
    await release(reader);
}

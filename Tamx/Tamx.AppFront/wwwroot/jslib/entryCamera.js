// Camara en vivo para las fotos de entrada del vehiculo
let stream = null;
let session = 0;

export async function start(video) {
    const current = ++session;
    const media = await navigator.mediaDevices.getUserMedia({
        video: { facingMode: { ideal: "environment" }, width: { ideal: 1920 }, height: { ideal: 1080 } },
        audio: false
    });

    // Se cerro mientras la camara arrancaba
    if (current !== session) {
        media.getTracks().forEach(track => track.stop());
        return;
    }

    stream = media;
    video.srcObject = media;
    await video.play();
}

// Devuelve el cuadro actual como JPG en base64, maximo 1600 px
export function capture(video) {
    if (!video.videoWidth) return null;

    const scale = Math.min(1, 1600 / Math.max(video.videoWidth, video.videoHeight));
    const canvas = document.createElement("canvas");
    canvas.width = Math.round(video.videoWidth * scale);
    canvas.height = Math.round(video.videoHeight * scale);
    canvas.getContext("2d").drawImage(video, 0, 0, canvas.width, canvas.height);

    return canvas.toDataURL("image/jpeg", 0.85).split(",")[1];
}

export function stop() {
    session++;
    if (!stream) return;

    stream.getTracks().forEach(track => track.stop());
    stream = null;
}

window.descargarDesdeUrl = function (url, fileName, mimeType) {
    fetch(url)
        .then(response => response.blob())
        .then(blob => {
            const blobUrl = URL.createObjectURL(new Blob([blob], { type: mimeType }));
            const link = document.createElement('a');
            link.href = blobUrl;
            link.download = fileName;
            document.body.appendChild(link);
            link.click();
            document.body.removeChild(link);
            URL.revokeObjectURL(blobUrl);
        });
};

//Abre el PDF en otra pestana; si el navegador la bloquea, lo descarga
window.abrirPdf = function (bytes, fileName) {
    const url = URL.createObjectURL(new Blob([bytes], { type: 'application/pdf' }));

    if (!window.open(url, '_blank')) {
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
    }

    setTimeout(() => URL.revokeObjectURL(url), 60000);
};

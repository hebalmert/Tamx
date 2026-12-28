//Firma con raton, dedo o lapiz
window.spixSignature = {
    canvas: null,
    drawn: false,

    init: function (canvasId) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;

        this.canvas = canvas;
        this.drawn = false;

        const context = canvas.getContext("2d");
        context.strokeStyle = "#000";
        context.lineWidth = 3;
        context.lineCap = "round";
        context.lineJoin = "round";

        let drawing = false;

        //El lienzo se ve mas pequeno o mas grande que su tamano real: se ajusta la posicion
        const point = event => {
            const rect = canvas.getBoundingClientRect();
            return [
                (event.clientX - rect.left) * canvas.width / rect.width,
                (event.clientY - rect.top) * canvas.height / rect.height
            ];
        };

        canvas.onpointerdown = event => {
            event.preventDefault();
            canvas.setPointerCapture(event.pointerId);
            drawing = true;
            context.beginPath();
            context.moveTo(...point(event));
        };

        canvas.onpointermove = event => {
            if (!drawing) return;
            context.lineTo(...point(event));
            context.stroke();
            this.drawn = true;
        };

        canvas.onpointerup = canvas.onpointercancel = () => drawing = false;
    },

    clear: function () {
        if (!this.canvas) return;
        this.canvas.getContext("2d").clearRect(0, 0, this.canvas.width, this.canvas.height);
        this.drawn = false;
    },

    //Vacio cuando no se ha firmado
    getBase64: function () {
        if (!this.canvas || !this.drawn) return "";
        return this.canvas.toDataURL("image/png").replace("data:image/png;base64,", "");
    }
};

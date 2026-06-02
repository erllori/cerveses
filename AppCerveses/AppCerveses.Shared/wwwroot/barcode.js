// Escaneig de codis de barres al navegador (best-effort).
// Funciona on hi hagi l'API BarcodeDetector (Chrome/Edge/Android).
// Retorna el codi llegit (string) o null si es cancel·la / no se suporta.
export async function scan() {
    if (!('BarcodeDetector' in window)) {
        alert("El teu navegador no suporta l'escaneig amb càmera. Introdueix el codi manualment.");
        return null;
    }

    const detector = new window.BarcodeDetector({
        formats: ['ean_13', 'ean_8', 'upc_a', 'upc_e', 'code_128', 'code_39']
    });

    let stream;
    try {
        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
    } catch (e) {
        alert('No s\'ha pogut accedir a la càmera: ' + e.message);
        return null;
    }

    return await new Promise((resolve) => {
        const overlay = document.createElement('div');
        overlay.style.cssText = 'position:fixed;inset:0;background:#000;z-index:9999;display:flex;flex-direction:column;align-items:center;justify-content:center;';

        const video = document.createElement('video');
        video.setAttribute('playsinline', '');
        video.style.cssText = 'max-width:100%;max-height:80%;';
        video.srcObject = stream;

        const cancel = document.createElement('button');
        cancel.textContent = 'Cancel·lar';
        cancel.style.cssText = 'margin-top:16px;padding:10px 24px;font-size:16px;';

        overlay.appendChild(video);
        overlay.appendChild(cancel);
        document.body.appendChild(overlay);
        video.play();

        let active = true;
        const cleanup = (result) => {
            if (!active) return;
            active = false;
            stream.getTracks().forEach(t => t.stop());
            overlay.remove();
            resolve(result);
        };

        cancel.onclick = () => cleanup(null);

        const tick = async () => {
            if (!active) return;
            try {
                const codes = await detector.detect(video);
                if (codes && codes.length > 0) {
                    cleanup(codes[0].rawValue);
                    return;
                }
            } catch (_) { /* ignora errors de frame */ }
            requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
    });
}

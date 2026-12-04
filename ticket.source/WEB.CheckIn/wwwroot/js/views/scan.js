(() => {
    const page = document.querySelector('.scan-page');
    if (!page) return;

    const reader = document.getElementById('reader');
    const video = document.getElementById('scan-video');
    const torchButton = document.getElementById('torch-button');
    const feedback = document.getElementById('scan-feedback');
    const successDialog = document.getElementById('modal-success');
    const errorDialog = document.getElementById('modal-error');
    const seatPosition = document.getElementById('seat-position');
    const errorTitle = document.getElementById('scan-error-title');
    const errorDetail = document.getElementById('error-detail');
    const canvas = document.createElement('canvas');
    const context = canvas.getContext('2d', { willReadFrequently: true });
    const scheduleId = Number.parseInt(page.dataset.scheduleId, 10);
    const apiUrl = page.dataset.checkinUrl;

    let stream = null;
    let animationId = 0;
    let isProcessing = false;
    let torchOn = false;
    let lastScanAt = 0;
    let lastDecodedText = null;
    let missingFrames = 0;
    let feedbackTimer = 0;

    function showFeedback(message, temporary = false) {
        window.clearTimeout(feedbackTimer);
        feedback.textContent = message;
        feedback.hidden = false;
        if (temporary) {
            feedbackTimer = window.setTimeout(() => { feedback.hidden = true; }, 3000);
        }
    }

    function showDialog(dialog) {
        dialog.hidden = false;
        dialog.querySelector('button').focus();
    }

    function resumeScan() {
        successDialog.hidden = true;
        errorDialog.hidden = true;
        isProcessing = false;
        torchButton.focus();
    }

    async function checkIn(decodedText) {
        if (isProcessing) return;
        isProcessing = true;
        lastDecodedText = decodedText;
        missingFrames = 0;
        navigator.vibrate?.(100);

        try {
            const response = await fetch(apiUrl, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ qrCodeHash: decodedText, scheduleId })
            });
            if (!response.ok) throw new Error('HTTP ' + response.status);

            const result = await response.json();
            const responseCode = result?.ResponseCode ?? result?.responseCode;
            if (Number(responseCode) === 1) {
                const data = result.Data ?? result.data;
                seatPosition.textContent = data?.SeatName ?? data?.seatName ?? '--';
                showDialog(successDialog);
            } else {
                errorTitle.textContent = 'Mã QR không hợp lệ';
                errorDetail.textContent = result?.ResponseMessage ?? result?.responseMessage
                    ?? 'Mã QR không hợp lệ hoặc đã được sử dụng.';
                showDialog(errorDialog);
            }
        } catch {
            errorTitle.textContent = 'Không thể check-in';
            errorDetail.textContent = 'Không kết nối được máy chủ. Vui lòng thử lại.';
            showDialog(errorDialog);
        }
    }

    function scanLoop(timestamp) {
        animationId = window.requestAnimationFrame(scanLoop);
        if (isProcessing || timestamp - lastScanAt < 180 || video.readyState < video.HAVE_CURRENT_DATA) return;
        lastScanAt = timestamp;

        const scale = Math.min(1, 640 / video.videoWidth);
        const width = Math.round(video.videoWidth * scale);
        const height = Math.round(video.videoHeight * scale);
        if (!width || !height) return;
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }

        context.drawImage(video, 0, 0, width, height);
        const image = context.getImageData(0, 0, width, height);
        const code = window.jsQR(image.data, width, height, { inversionAttempts: 'attemptBoth' });
        if (!code?.data) {
            if (++missingFrames >= 6) lastDecodedText = null;
            return;
        }

        missingFrames = 0;
        if (code.data !== lastDecodedText) void checkIn(code.data);
    }

    async function openCamera() {
        if (!context || !window.jsQR) {
            showFeedback('Không thể khởi động trình quét mã QR. Vui lòng tải lại trang.');
            return;
        }
        if (!navigator.mediaDevices?.getUserMedia) {
            showFeedback('Trình duyệt này không hỗ trợ camera quét mã QR.');
            return;
        }
        if (!Number.isInteger(scheduleId) || scheduleId <= 0 || !apiUrl) {
            showFeedback('Không tìm thấy suất diễn để check-in.');
            return;
        }

        try {
            try {
                stream = await navigator.mediaDevices.getUserMedia({
                    audio: false,
                    video: { facingMode: { exact: 'environment' }, width: { ideal: 1280 }, height: { ideal: 720 } }
                });
            } catch {
                stream = await navigator.mediaDevices.getUserMedia({
                    audio: false,
                    video: { facingMode: 'environment' }
                });
            }

            video.srcObject = stream;
            await video.play();
            reader.classList.add('is-active');
            feedback.hidden = true;
            animationId = window.requestAnimationFrame(scanLoop);
        } catch {
            stream?.getTracks().forEach(track => track.stop());
            stream = null;
            showFeedback('Không mở được camera. Vui lòng cấp quyền truy cập camera và thử lại.');
        }
    }

    async function toggleTorch() {
        const track = stream?.getVideoTracks()[0];
        if (!track) {
            showFeedback('Camera chưa sẵn sàng.', true);
            return;
        }

        const capabilities = track.getCapabilities?.();
        if (!capabilities?.torch) {
            showFeedback('Thiết bị không hỗ trợ đèn flash.', true);
            return;
        }

        try {
            const nextState = !torchOn;
            await track.applyConstraints({ advanced: [{ torch: nextState }] });
            torchOn = nextState;
            torchButton.classList.toggle('is-on', torchOn);
            torchButton.setAttribute('aria-pressed', String(torchOn));
            torchButton.setAttribute('aria-label', torchOn ? 'Tắt đèn flash' : 'Bật đèn flash');
        } catch {
            showFeedback('Không thể điều khiển đèn flash trên thiết bị này.', true);
        }
    }

    document.getElementById('scan-continue').addEventListener('click', resumeScan);
    document.getElementById('scan-retry').addEventListener('click', resumeScan);
    torchButton.addEventListener('click', toggleTorch);

    document.addEventListener('keydown', event => {
        if (!successDialog.hidden || !errorDialog.hidden) {
            if (event.key === 'Escape') resumeScan();
            if (event.key === 'Tab') {
                event.preventDefault();
                (successDialog.hidden ? errorDialog : successDialog).querySelector('button').focus();
            }
        }
    });

    window.addEventListener('pagehide', () => {
        window.cancelAnimationFrame(animationId);
        window.clearTimeout(feedbackTimer);
        stream?.getTracks().forEach(track => track.stop());
    });

    void openCamera();
})();

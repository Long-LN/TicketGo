'use strict';
(function () {
    let saving = false;
    document.querySelectorAll('[data-ticket-qr]').forEach(element => {
        const qr = qrcode(0, 'M');
        qr.addData(element.getAttribute('data-ticket-qr'), 'Byte');
        qr.make();
        element.innerHTML = qr.createSvgTag(3, 4);
        element.removeAttribute('data-ticket-qr');
    });
    $(document).on('click', '.js-ticket-revoke', async function () {
        if (saving) return;
        saving = true;
        try {
            const answer = await Swal.fire({ title: 'Vô hiệu vé', text: 'QR sẽ không còn hiệu lực. Đơn hàng và ghế đã bán được giữ nguyên.', input: 'text', inputAttributes: { maxlength: 255 }, showCancelButton: true, confirmButtonText: 'Vô hiệu', cancelButtonText: 'Hủy', inputValidator: value => value.trim() ? undefined : 'Cần nhập lý do vô hiệu vé.' });
            if (!answer.isConfirmed) return;
            const result = await $.post(UrlRoot + 'Ticket/RevokeTicketLocal', { TicketId: this.dataset.ticketId, Reason: answer.value.trim() });
            if (!result || result.ResponseCode !== 1) {
                await Swal.fire({ title: 'Chưa vô hiệu vé', text: result?.Description || 'Không xử lý được yêu cầu.', icon: 'error' });
                return;
            }
            window.location.reload();
        } catch (_) {
            await Swal.fire({ title: 'Chưa xác nhận kết quả', text: 'Hãy tải lại chi tiết vé để kiểm tra trước khi thử lại.', icon: 'error' });
        } finally { saving = false; }
    });
}());

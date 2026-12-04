(() => {
    'use strict';

    const button = document.getElementById('downloadTicketPdf');
    const dataElement = document.getElementById('transactionTicketPdfData');
    const status = document.getElementById('ticketPdfStatus');
    if (!button || !dataElement || !status) {
        return;
    }

    let resourcesPromise;

    function readDataUrl(blob) {
        return new Promise((resolve, reject) => {
            const reader = new FileReader();
            reader.onload = () => { resolve(reader.result); };
            reader.onerror = () => { reject(reader.error); };
            reader.readAsDataURL(blob);
        });
    }

    function loadScript(url, isLoaded) {
        return new Promise((resolve, reject) => {
            if (isLoaded()) {
                resolve();
                return;
            }
            const script = document.createElement('script');
            script.src = url;
            script.onload = () => { resolve(); };
            script.onerror = () => {
                script.remove();
                reject(new Error('Không tải được thư viện PDF.'));
            };
            document.head.appendChild(script);
        });
    }

    function loadResources() {
        if (resourcesPromise) {
            return resourcesPromise;
        }

        resourcesPromise = (async () => {
            const library = loadScript(button.dataset.libraryUrl, () => Boolean(window.pdfMake));
            const qrLibrary = loadScript(button.dataset.qrLibraryUrl, () => Boolean(window.qrcode));
            const logoRequest = fetch(button.dataset.logoUrl).then(async response => {
                if (!response.ok) {
                    throw new Error('Không tải được logo vé.');
                }
                return readDataUrl(await response.blob());
            });
            const vfs = {};
            const fontRequests = ['font-0.ttf', 'font-3.ttf', 'font-7.ttf'].map(async file => {
                const response = await fetch(button.dataset.fontsUrl + file);
                if (!response.ok) {
                    throw new Error('Không tải được phông chữ vé.');
                }
                vfs[file] = (await readDataUrl(await response.blob())).split(',')[1];
            });
            const [logo] = await Promise.all([logoRequest, library, qrLibrary, ...fontRequests]);
            window.qrcode.stringToBytes = window.qrcode.stringToBytesFuncs['UTF-8'];
            window.pdfMake.addVirtualFileSystem(vfs);
            window.pdfMake.addFonts({
                Manrope: { normal: 'font-0.ttf', bold: 'font-3.ttf', italics: 'font-0.ttf', bolditalics: 'font-3.ttf' },
                Playfair: { normal: 'font-7.ttf', bold: 'font-7.ttf', italics: 'font-7.ttf', bolditalics: 'font-7.ttf' }
            });
            return logo;
        })().catch(error => {
            resourcesPromise = null;
            throw error;
        });
        return resourcesPromise;
    }

    function createDocument(data, logo) {
        const orderCode = String(data.paymentCode || data.orderId);
        const wine = '#601528';
        const accent = '#882a3b';
        const cream = '#fbf5e9';
        const paper = '#fffcf5';
        const tint = '#f3e4d8';
        const line = '#dcc8bb';
        const muted = '#665456';
        const panel = (rows, margin) => ({
            margin,
            table: { widths: ['*'], dontBreakRows: true, body: rows },
            layout: {
                hLineWidth: () => 1, vLineWidth: () => 1,
                hLineColor: () => line, vLineColor: () => line,
                paddingLeft: () => 16, paddingRight: () => 16,
                paddingTop: () => 10, paddingBottom: () => 10
            }
        });

        const pages = data.tickets.map((ticket, index) => {
            const qr = window.qrcode(0, 'M');
            qr.addData(ticket.qrCodeHash);
            qr.make();
            const seat = ticket.seatLabel ? 'Ghế ' + ticket.seatLabel : 'Ghế chưa chỉ định';
            const notes = [];
            if (data.localTrial) {
                notes.push({ text: 'Vé thử nghiệm local · Không thu tiền', bold: true, color: accent });
            }
            if (data.voucherCode) {
                const amount = new Intl.NumberFormat('vi-VN');
                notes.push({ text: 'Ưu đãi ' + data.voucherCode + ' · Giảm ' + amount.format(data.discountAmount) + ' đ · Tổng đơn ' + amount.format(data.totalAmount) + ' đ' });
            }

            return {
                pageBreak: index > 0 ? 'before' : undefined,
                stack: [
                    {
                        columns: [
                            { image: logo, width: 128 },
                            { stack: [
                                { text: 'Mã đơn vé', color: muted, fontSize: 9 },
                                { text: orderCode, color: wine, fontSize: 10, bold: true }
                            ], width: '*', alignment: 'right' }
                        ],
                        columnGap: 24,
                        margin: [0, 0, 0, 20]
                    },
                    { text: 'VÉ ĐIỆN TỬ', color: accent, fontSize: 10, bold: true, characterSpacing: 1.8, margin: [0, 0, 0, 5] },
                    { text: data.showName || 'Chương trình biểu diễn', font: 'Playfair', color: wine, fontSize: 25, lineHeight: 1.1 },
                    panel([
                        [{ fillColor: paper, stack: [
                            { text: 'Lịch diễn', fontSize: 10, color: muted },
                            { text: data.scheduleTime || '—', bold: true, margin: [0, 2, 0, 0] }
                        ] }],
                        [{ fillColor: paper, stack: [
                            { text: 'Địa điểm', fontSize: 10, color: muted },
                            { text: data.hallName || '—', bold: true, margin: [0, 2, 0, 0] }
                        ] }]
                    ], [0, 14, 0, 0]),
                    panel([
                        [{ fillColor: tint, stack: [
                            { text: seat, font: 'Playfair', color: wine, fontSize: 21 },
                            { text: ticket.seatTypeName || 'Vé xem biểu diễn', color: muted, fontSize: 10 }
                        ], alignment: 'center' }],
                        [{ fillColor: '#ffffff', stack: [
                            { svg: qr.createSvgTag(2, 8), width: 190, alignment: 'center' },
                            { text: 'Trình mã QR tại cửa soát vé', color: wine, fontSize: 11, bold: true, alignment: 'center' }
                        ] }]
                    ], [30, 16, 30, 0]),
                    { stack: notes, margin: [0, 10, 0, 0], color: muted, fontSize: 9, alignment: 'center' },
                    { text: 'Giữ mã QR riêng tư để bảo đảm quyền lợi của bạn.', margin: [0, 12, 0, 0], color: muted, fontSize: 10, alignment: 'center' }
                ]
            };
        });

        return {
            pageSize: { width: 440, height: 740 },
            pageMargins: [26, 30, 26, 24],
            background: { canvas: [
                { type: 'rect', x: 0, y: 0, w: 440, h: 740, color: cream },
                { type: 'rect', x: 0, y: 0, w: 440, h: 6, color: wine }
            ] },
            defaultStyle: { font: 'Manrope', fontSize: 13, color: '#2d1d20' },
            info: { title: 'Vé TicketGO - ' + orderCode, author: 'TicketGO' },
            content: pages
        };
    }

    button.addEventListener('click', async () => {
        if (button.disabled) {
            return;
        }
        const originalText = button.textContent;
        button.disabled = true;
        button.setAttribute('aria-busy', 'true');
        button.textContent = 'ĐANG TẠO PDF...';
        status.hidden = true;
        try {
            const data = JSON.parse(dataElement.textContent);
            if (!data.tickets?.length || data.tickets.some(ticket => !ticket.qrCodeHash?.trim())) {
                throw new Error('Thông tin mã QR vé chưa đầy đủ. Vui lòng tải lại trang và thử lại.');
            }
            const logo = await loadResources();
            const orderCode = String(data.paymentCode || data.orderId).replace(/[^\p{L}\p{N}_-]/gu, '_');
            await window.pdfMake.createPdf(createDocument(data, logo)).download('Ve-TicketGO-' + orderCode + '.pdf');
            status.textContent = 'Đã tạo PDF gồm ' + data.tickets.length + ' vé, mỗi vé một trang.';
            status.hidden = false;
        } catch (error) {
            console.error('Không xuất được vé PDF', error);
            status.textContent = error.message?.startsWith('Thông tin mã QR')
                ? error.message : 'Không tải được vé PDF. Vui lòng thử lại.';
            status.hidden = false;
        } finally {
            button.disabled = false;
            button.removeAttribute('aria-busy');
            button.textContent = originalText;
        }
    });
})();

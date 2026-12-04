(function (window, $) {
    'use strict';
    // Bookkeeping is local; only Admin's ownership/state checks authorize physical deletion.
    window.ContentMediaUploads = function (endpoint, folder, token, successCode) {
        const pending = new Set();
        const deleting = new Map();
        const storageKey = 'Ticket.ContentMediaCleanup.v1:' + endpoint + ':' + folder;
        let queue = [];
        function readQueue() {
            try {
                if (window.localStorage) {
                    const stored = JSON.parse(window.localStorage.getItem(storageKey) || '[]');
                    if (Array.isArray(stored)) {
                        queue = stored.filter(item => item && ['discard', 'recover'].includes(item.kind) && typeof item.value === 'string');
                    }
                }
            } catch (_) { console.warn('Không đọc được danh sách ảnh cần dọn lại.'); }
            return queue.slice();
        }
        function updateQueue(kind, value, remove) {
            queue = readQueue().filter(item => item.kind !== kind || item.value !== value);
            if (!remove) { queue.push({ kind, value }); }
            try {
                if (window.localStorage) { window.localStorage.setItem(storageKey, JSON.stringify(queue)); }
            } catch (_) { console.warn('Không lưu được danh sách ảnh cần dọn lại.'); }
        }
        function cleanup(kind, value) {
            const key = kind + ':' + value;
            if (deleting.has(key)) { return deleting.get(key); }
            updateQueue(kind, value, false);
            const data = kind === 'recover' ? { Receipt: value, FilePath: folder } : { FullPath: value, FilePath: folder };
            const operation = Promise.resolve().then(() => $.ajax({
                url: kind === 'recover' ? endpoint.replace(/Discard$/, 'Recover') : endpoint,
                type: 'POST', contentType: 'application/json', dataType: 'json',
                data: JSON.stringify(data), headers: { 'X-CSRF-TOKEN': token }
            })).then(response => {
                if (response && response.ResponseCode === successCode) {
                    updateQueue(kind, value, true);
                    return true;
                }
                console.warn('Ảnh được giữ lại; sẽ thử dọn lại khi mở luồng tải ảnh:', response?.Description || 'Chưa xác nhận được việc xóa.');
                return false;
            }).catch(() => {
                console.warn('Chưa xác nhận được việc dọn ảnh; yêu cầu được giữ lại để thử lại.');
                return false;
            }).finally(() => deleting.delete(key));
            deleting.set(key, operation);
            return operation;
        }
        this.track = function (url) { pending.add(url); };
        this.keep = function (urls) { urls.forEach(url => pending.delete(url)); };
        this.recover = function (response) {
            const receipt = response?.Extend;
            if (response?.ResponseCode !== successCode && typeof receipt === 'string' && receipt.startsWith('recovery:')) {
                return cleanup('recover', receipt.substring('recovery:'.length));
            }
            return Promise.resolve();
        };
        this.retryCleanup = function () {
            return Promise.all(readQueue().map(item => cleanup(item.kind, item.value)));
        };
        this.discard = function (url) {
            if (!pending.has(url)) { return Promise.resolve(); }
            return cleanup('discard', url).then(deleted => { if (deleted) { pending.delete(url); } });
        };
        this.discardExcept = function (urls) {
            const retained = new Set(urls);
            return Promise.all(Array.from(pending).filter(url => !retained.has(url)).map(url => this.discard(url)));
        };
        this.discardAll = function () { return this.discardExcept([]); };
        // One bounded pass per tracker; no polling loop or background worker.
        Promise.resolve().then(() => this.retryCleanup());
    };
})(window, jQuery);

const ticketVietnamDate = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Asia/Ho_Chi_Minh', day: '2-digit', month: '2-digit', year: 'numeric'
});
const ticketVietnamClock = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Asia/Ho_Chi_Minh', hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
});

window.utils = {
    formatVietnamDateTime(value) {
        const date = new Date(value);
        return ticketVietnamClock.format(date) + ' ' + ticketVietnamDate.format(date);
    },
    formatCountdown(seconds) {
        const minutes = String(Math.floor(seconds / 60)).padStart(2, '0');
        return minutes + ':' + String(seconds % 60).padStart(2, '0');
    },
    urlRoot: '',
    deviceDetail: function () {
        var detectDevice = this.LocalStorageHelper(1, 'Legacy_device_secure');
        if (detectDevice === null || detectDevice === undefined || detectDevice === '') {
            try {
                var client = new ClientJS();
                detectDevice = '';
                detectDevice += 'fingerprint:' + client.getFingerprint();
                var deviceBrowser = client.getBrowser();
                deviceBrowser = (deviceBrowser === 'Chrome' && client.getUserAgentLowerCase().indexOf("coc_coc") >= 0) ? 'Coccoc' : deviceBrowser;
                detectDevice += ';devicebrowser:' + deviceBrowser;
                detectDevice += ';OS:' + (client.getOS() + '-' + client.getOSVersion());
                var device = client.getDevice();
                device = device === undefined ? 'PC' : device;
                detectDevice += ';device:' + device;
                var deviceType = client.getDeviceType();
                deviceType = deviceType === undefined ? 'PC' : deviceType;
                detectDevice += ';devicetype:' + deviceType;
                detectDevice += ';resolution:' + client.getCurrentResolution();
                this.LocalStorageHelper(0, 'Legacy_device_secure', detectDevice);
            }
            catch (err) {
                console.log(err.message);
            }
        }

        return detectDevice;
    },
    LocalStorageHelper: function (type, key, data) {
        try {
            if (typeof (Storage) === "undefined") return '';
            //set
            if (type === 0) {
                if (data === null || data === undefined || data === '') return;
                if (key === 'Legacy_device_secure') {
                    localStorage.setItem(key, CryptoJS.AES.encrypt(data, "4cab17a1134e44d298506398cafd5235"));
                }
                else {
                    localStorage.setItem(key, data);
                }
            }
            //get
            else {
                if (key === 'Legacy_device_secure') {
                    var decrypted = CryptoJS.AES.decrypt(localStorage.getItem(key), "4cab17a1134e44d298506398cafd5235");
                    return decrypted.toString(CryptoJS.enc.Utf8);
                }
                return localStorage.getItem(key);
            }
        } catch (e) {
            console.log(e.message);
            return '';
        }
    }
}

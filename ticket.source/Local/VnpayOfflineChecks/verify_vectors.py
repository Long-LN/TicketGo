"""Independent Python stdlib oracle; synthetic public fixture key, no I/O outside this folder."""
import hashlib
import hmac
import json
import sys
from pathlib import Path
from urllib.parse import quote_plus

KEY = bytes(range(32))  # Public test bytes, never a merchant credential.
ROOT = Path(__file__).resolve().parent


def vector(fields):
    # Match .NET form encoding; Python always leaves '~' unescaped by default.
    def encode(value):
        return quote_plus(value, safe='!*()').replace('~', '%7E')

    canonical = '&'.join(f'{encode(key)}={encode(value)}' for key, value in sorted(fields.items()) if value)
    signature = hmac.new(KEY, canonical.encode('utf-8'), hashlib.sha512).hexdigest()
    return {'fields': fields, 'canonical': canonical, 'signature': signature, 'query': canonical + '&vnp_SecureHash=' + signature}


def expected():
    request = {
        'vnp_Version': '2.1.0', 'vnp_Command': 'pay', 'vnp_TmnCode': 'OFFLINE1',
        'vnp_Amount': '12500000', 'vnp_CreateDate': '20261110235859', 'vnp_ExpireDate': '20261111000859',
        'vnp_CurrCode': 'VND', 'vnp_IpAddr': '127.0.0.1', 'vnp_Locale': 'vn',
        'vnp_OrderInfo': 'Thanh toan don hang OFFLINE20261110001', 'vnp_OrderType': 'other',
        'vnp_ReturnUrl': 'http://127.0.0.1:5613/thanh-toan/vnpay/return', 'vnp_TxnRef': 'OFFLINE20261110001',
    }
    notification = {
        'vnp_TmnCode': 'OFFLINE1', 'vnp_TxnRef': 'OFFLINE20261110001', 'vnp_Amount': '12500000',
        'vnp_TransactionNo': '1000001', 'vnp_ResponseCode': '00', 'vnp_TransactionStatus': '00',
        'vnp_BankCode': 'NCB', 'vnp_OrderInfo': 'Thanh toan don hang OFFLINE20261110001', 'vnp_PayDate': '20261111000100',
    }
    return {'scope': 'OFFLINE_SYNTHETIC_ONLY', 'key_source': 'public byte sequence 0..31',
            'request': vector(request), 'notification': vector(notification),
            'encoding': vector({'vnp_Extra': 'a+b &c=/%~!*()é', 'vnp_Z': 'last'})}


if __name__ == '__main__':
    path = ROOT / 'offline-vectors.json'
    data = expected()
    if sys.argv[1:] == ['--write']:
        path.write_text(json.dumps(data, indent=2) + '\n', encoding='utf-8')
    elif sys.argv[1:]:
        raise SystemExit('Usage: python verify_vectors.py [--write]')
    if json.loads(path.read_text(encoding='utf-8')) != data:
        raise SystemExit('FAIL: offline vectors differ from independent Python oracle')
    print('PASS: independent Python HMAC-SHA512 request and notification vectors (no network or database)')

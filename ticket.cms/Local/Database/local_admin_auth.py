"""Sign test calls as an explicit local staff actor; no fallback identity or remote URL."""

import base64
import hashlib
import hmac
import json
import time
import urllib.parse

import local_db


def headers(user_id, username, path, method='POST', *, issued_at=None, secret=None, key=None, signed_path=None):
    if not isinstance(user_id, int) or user_id <= 0 or not username:
        raise ValueError('An explicit positive local staff identity is required.')
    if not path.startswith('/v1.0/') or urllib.parse.urlsplit(path).netloc:
        raise ValueError('Only local Admin API paths are allowed.')
    auth = json.loads((local_db.RUNTIME / 'admin-api-auth.json').read_text(encoding='utf-8'))
    payload = {'UserId': user_id, 'Username': username,
               'Action': method + ':' + (signed_path if signed_path is not None else path),
               'IssuedAt': int(time.time()) if issued_at is None else issued_at}
    encoded = base64.urlsafe_b64encode(json.dumps(payload, separators=(',', ':')).encode('utf-8')).rstrip(b'=')
    signature = hmac.new((secret if secret is not None else auth['AdminActorSigningKey']).encode('utf-8'), encoded, hashlib.sha256).digest()
    return {'X-API-KEY': key if key is not None else auth['AdminApiKey'],
            'X-Ticket-Cms-Actor': (encoded + b'.' + base64.urlsafe_b64encode(signature).rstrip(b'=')).decode('ascii')}

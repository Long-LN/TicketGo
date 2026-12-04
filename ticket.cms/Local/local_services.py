"""Fixed loopback infrastructure transport for the workspace; no remote configuration."""

import datetime
import hashlib
import hmac
import json
import re
import socket
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, response, code, message, headers, new_url):
        raise RuntimeError('Local infrastructure redirects are disabled.')


class LocalS3:
    def __init__(self, bucket='ticket-local'):
        if bucket != 'ticket-local' and not re.fullmatch(r'ticket-seed-test-[0-9a-f]{32}', bucket):
            raise ValueError('Only the workspace bucket or a run-owned test bucket is allowed.')
        config_path = Path(__file__).resolve().parents[1] / 'APIs.CDN/config/appsettings.Development.json'
        config = json.loads(config_path.read_text(encoding='utf-8-sig'))['Minio']
        if not config['AccessKey'] or not config['SecretKey']:
            raise RuntimeError('Configure the local storage credentials in the CDN development settings.')
        self.access_key = config['AccessKey']
        self.secret_key = config['SecretKey']
        self.bucket = bucket
        self.opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())

    def request(self, method, key='', data=b'', headers=None, query=''):
        if key.startswith('/') or '..' in key.split('/') or '?' in key or '#' in key:
            raise ValueError('Invalid local object key.')
        path = '/' + self.bucket + ('/' + urllib.parse.quote(key, safe='/') if key else '')
        now = datetime.datetime.now(datetime.timezone.utc)
        date = now.strftime('%Y%m%d')
        stamp = now.strftime('%Y%m%dT%H%M%SZ')
        payload_hash = hashlib.sha256(data).hexdigest()
        signed_headers = {'host': '127.0.0.1:9100', 'x-amz-content-sha256': payload_hash, 'x-amz-date': stamp}
        canonical_headers = ''.join(key + ':' + value + '\n' for key, value in sorted(signed_headers.items()))
        names = ';'.join(sorted(signed_headers))
        canonical = '\n'.join([method, path, query, canonical_headers, names, payload_hash])
        scope = date + '/us-east-1/s3/aws4_request'
        signing = ('AWS4' + self.secret_key).encode('utf-8')
        for value in (date, 'us-east-1', 's3', 'aws4_request'):
            signing = hmac.new(signing, value.encode('ascii'), hashlib.sha256).digest()
        signature = hmac.new(signing, ('AWS4-HMAC-SHA256\n' + stamp + '\n' + scope + '\n' + hashlib.sha256(canonical.encode('utf-8')).hexdigest()).encode('utf-8'), hashlib.sha256).hexdigest()
        signed_headers['Authorization'] = 'AWS4-HMAC-SHA256 Credential=' + self.access_key + '/' + scope + ', SignedHeaders=' + names + ', Signature=' + signature
        signed_headers.update(headers or {})
        request = urllib.request.Request('http://127.0.0.1:9100' + path + ('?' + query if query else ''), data=data if method in ('PUT', 'POST') else None, headers=signed_headers, method=method)
        try:
            response = self.opener.open(request, timeout=5)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            return response.status, response.read()


def redis_ping():
    with socket.create_connection(('127.0.0.1', 6480), timeout=3) as connection:
        connection.sendall(b'*1\r\n$4\r\nPING\r\n')
        if connection.recv(64) != b'+PONG\r\n':
            raise RuntimeError('The workspace Redis did not return PONG.')


def seed_image(storage, content):
    key = 'Ticket/Banner/local-placeholder.png'
    status, current = storage.request('GET', key)
    if status == 200:
        return 'UNCHANGED' if current == content else 'PRESERVED_EXISTING_CONTENT'
    if status != 404:
        raise RuntimeError('Local media read failed before seeding (HTTP ' + str(status) + ').')
    status, _ = storage.request('PUT', key, content, {'Content-Type': 'image/png', 'If-None-Match': '*'})
    if status == 412:
        return 'PRESERVED_CONCURRENT_WRITE'
    if status != 200:
        raise RuntimeError('Local media conditional creation failed (HTTP ' + str(status) + ').')
    status, current = storage.request('GET', key)
    if status != 200 or current != content:
        raise RuntimeError('Local media readback differs from the fixture.')
    return 'CREATED'

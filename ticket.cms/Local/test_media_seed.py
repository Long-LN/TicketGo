"""Exercise fresh S3 seeding in an explicitly run-owned bucket, never user objects."""

import json
from pathlib import Path
import uuid

from local_services import LocalS3, seed_image


def main():
    bucket = 'ticket-seed-test-' + uuid.uuid4().hex
    storage = LocalS3(bucket)
    content = (Path(__file__).resolve().parent / 'Database/Assets/local-placeholder.png').read_bytes()
    key = 'Ticket/Banner/local-placeholder.png'
    created = False
    checks = []
    try:
        status, _ = storage.request('PUT')
        if status != 200:
            raise RuntimeError('Cannot create the run-owned local test bucket.')
        created = True
        if seed_image(storage, content) != 'CREATED':
            raise RuntimeError('Fresh fixture was not created.')
        checks.append('fresh_create_and_readback')
        if seed_image(storage, content) != 'UNCHANGED':
            raise RuntimeError('Repeated fixture seeding changed the object.')
        checks.append('repeat_unchanged')
        # This object is owned by this test run; emulate user replacement here only.
        replacement = b'run-owned replacement; preserve this content'
        status, _ = storage.request('PUT', key, replacement)
        if status != 200 or seed_image(storage, content) != 'PRESERVED_EXISTING_CONTENT':
            raise RuntimeError('Seeding did not preserve replacement content.')
        if storage.request('GET', key) != (200, replacement):
            raise RuntimeError('Replacement content was overwritten.')
        checks.append('replacement_preserved')
        status, _ = storage.request('PUT', key, content, {'If-None-Match': '*'})
        if status != 412 or storage.request('GET', key) != (200, replacement):
            raise RuntimeError('S3 conditional creation did not prevent concurrent overwrite.')
        checks.append('conditional_write_protects_existing_object')
    finally:
        # Only the random bucket successfully created by this process can be cleaned.
        if created:
            status, _ = storage.request('DELETE', key)
            if status != 204:
                raise RuntimeError('Run-owned test object cleanup failed: ' + bucket)
            status, _ = storage.request('DELETE')
            if status != 204:
                raise RuntimeError('Run-owned test bucket cleanup failed: ' + bucket)
    if storage.request('HEAD')[0] != 404:
        raise RuntimeError('Run-owned bucket cleanup could not be verified.')
    report = {'result': 'PASS', 'checks': checks, 'bucket': bucket, 'cleanup_verified': True,
              'user_bucket_mutated': False, 'volumes_deleted': False}
    (Path(__file__).resolve().parent / '.runtime/media-seed-test.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()

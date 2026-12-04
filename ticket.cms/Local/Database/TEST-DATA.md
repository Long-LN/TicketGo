# Ownership và phạm vi dữ liệu kiểm thử

- `Local/MediaLifecycleChecks/CommonBatchTests.cs` và `CommonBatchTransportTests.cs`: mock media/HTTP handler trong bộ nhớ, không network/DB/object writes. `Local/Browser/check-common-upload.cjs`: Chrome DOM offline + jQuery/module thật, callback Ajax giả, chặn mọi request trước transport; chỉ dọn profile `Local/.runtime/common-browser-<UUID>` do run vừa tạo sau containment/UUID check. Không coi kết quả này là CMS/API/CDN end-to-end. HTTP `test_common_upload.py` đã thêm missingFiles nhưng chưa chạy trên code02/11 do runtimeFAIL; không chạy khi dependencies chưa ổn định hoặc để cleanup fixture dở.

- `http_smoke.py`: dữ liệu nội dung/phòng/show/lịch là user-managed, chỉ đọc qua `smoke_expectations.py`. Không reset/seed/đổi tên. Đọc DB đã xác minh ownership trước khi HTTP, so ID + field + thứ tự public; news so predicate visibility hiện tại và cả tập bị loại. Login tạo session/audit theo ứng dụng; test hủy chỉ gửi đường đã chặn, không ghi hủy/hoàn tiền.
- Thiếu dữ liệu cho ca bắt buộc ghi BLOCKED, không tự tạo hoặc sửa nội dung người dùng. API sai nội dung, ID, thứ tự, quyền hoặc response ghi FAIL. File `.runtime/http-smoke.json` luôn ghi kết quả lần chạy mới, không giữ PASS cũ sau failure. Không lưu body, mật khẩu hoặc cookie.
- Seed lịch sử ID thấp và actor `local-seed` không còn là dấu hiệu ownership để cleanup: người dùng đã chỉnh dữ liệu này. Không được xóa/cập nhật dữ liệu dựa riêng vào ID/tên seed.
- Mutation suite `ContractTests` P0/P1/P2 là legacy, có mutation và tham chiếu seed. Không chạy nguyên suite để kiểm tra thay đổi smoke. Phải rà từng write target/ownership trước khi dùng cho task mới; kết quả cũ không thay thế nghiệm thu mới.
- Test mutation mới phải tạo run ID ngẫu nhiên, lưu ID vừa tạo, và chỉ sửa các ID thuộc run đó. Ưu tiên một transaction với rollback cho test read procedure; không dùng SP có START TRANSACTION/COMMIT bên trong nếu dự kiến rollback fixture bên ngoài. Không xóa theo prefix rộng, không sửa user data để tạo tình huống lỗi.
- `test_for_sale.py` / `test_public_shows.py`: fixture UUID trong transaction, chỉ gọi read SP không commit nội bộ, rollback rồi xác minh không còn. API cases chỉ đọc dữ liệu hiện tại và so predicate. `test_seed_replay.py` tạo hai schema UUID riêng trên instance đã xác minh; chạy schema/seed trong namespace đó, cleanup chỉ hai schema vừa tạo và xác minh không còn. `Local/test_media_seed.py` tương tự với bucket UUID riêng. Không dùng namespace cũ làm ownership cho run mới.
- `content_acceptance.py` có ghi qua CMS và đọc DB/public: tạo fixture tên UUID riêng tại vị trí trống; ghi ID vào `.runtime/content-acceptance.json`, cleanup chỉ exact ID/tên/actor của run. Truy vấn public dùng query cache riêng; không coi là đã kiểm cache URL canonical hoặc browser. Không thay status/giá/grants/nội dung user để tạo scenario; CMS audit log test được giữ.
- `test_content_positions.py` gọi SP ghi Staff/Sponsor với actor UUID riêng; kiểm trùng insert/update, exclude-self, reuse sau soft-delete và hai insert đồng thời. Snapshot toàn bộ user rows trước/sau phải khớp; cleanup chỉ actor + exact tên fixture của run. Không dùng transaction ngoài để giả rollback SP có COMMIT bên trong.
- `test_admin_logs.py`: tạo staff UUID qua CMS, chỉ cấp/thu hồi quyền của staff đó và đổi mật khẩu fixture. Tạo log với exact ID/marker trong khoảng thời gian ngẫu nhiên 1901–1941 đã xác minh trống; kiểm lại ownership ngay trước gọi route xóa. Cleanup chỉ exact ID + marker; giữ audit/session thực của các thao tác. Snapshot log/account có sẵn và grants trước/sau phải khớp. Quét runtime log từ byte offset trước test, chỉ báo boolean lộ credential/hash; không sao chép nội dung log hoặc credential vào evidence. Excel được kiểm nội dung/không có formula bằng ZIP/XML trong bộ nhớ.
- `test_news_acceptance.py`: tạo category/article/staff UUID riêng qua CMS, dùng media local có sẵn chỉ đọc và so bytes sau test. Public detail chỉ gọi ArticleID của run vì route tăng ViewCount. Snapshot toàn bộ category/article user trước/sau; cleanup exact ID + tên/slug + creator; giữ audit/session. Query cache UUID riêng tránh tác động cache người dùng; theo DEC-A11, cùng URL/body phải phản ánh ngay update/hide/delete trong local. Không flush Redis hay sửa timestamps/view count bài người dùng.
- `test_banner_reads.py`: Banners/BannerCategories chỉ đọc; gửi stale revision/CSRF sai để kiểm gate trước mutation, so hash toàn bộ rows trước/sau. `test_banner_batch_isolated.py`: copy chữ ký/body routine runtime trong bộ nhớ vào schema `cms_banner_test_<UUID>` vừa tạo, chỉ ba bảng fixture + marker ownership; concurrency dùng hai connection riêng trên schema đó. Drop đúng schema sau đối chiếu marker/UUID, user snapshots phải khớp. `--candidate 022-banner-batch-complete.sql` chỉ test candidate trong namespace riêng; không đồng nghĩa đã apply vào ticket_local. Chỉ `apply_banner_batch.py` theo DEC-A12 mới apply riêng 022 và ghi report phân biệt applied/deployed matches.
- `test_content_media.py`: upload 5 object mới bằng CMS/CDN, fixture service dùng title UUID; không xóa file có sẵn. Hash SiteServices user, so toàn bộ object key/ETag/size trước/sau; cleanup exact title/creator, kiểm mọi cột text/JSON nghiệp vụ không còn tham chiếu trước khi DELETE object đúng URL mới. Redis chỉ xóa key SHA256 của object mới với CAS giá trị/owner, không flush. Giữ audit/session. `content-media.json` lưu kết quả, không chứa receipt/token.
- `test_editor_media.py`: probe an toàn tham chiếu của hai generic delete route trên 2 ảnh upload mới/2 bài viết/1 category UUID. Chủ động gọi xóa chỉ file mới để kiểm file còn được bài viết sử dụng; lỗi tái hiện 30/10 được giữ ở report UUID. Cleanup exact run slug/category/creator, kiểm không còn tham chiếu trước khi xóa object còn lại; snapshot NewsArticles/NewsCategories và object user phải giữ nguyên. FAIL không được đổi thành PASS trước khi sửa/kiểm chứng behavior. `Local/MediaLifecycleChecks` và `Tests/Frontend/content-media-uploads.test.cjs` hoàn toàn in-memory, không DB/Redis/CDN.
- `test_media_library.py`: 4 object mới PNG/JPG/JPEG qua MediaManager/AjaxUpload, tên trùng vẫn phải trả key UUID khác. So paged list/count/order/URL với inventory S3 local; invalid input/oversize/auth/rights/revoke không tạo object. Staff UUID riêng được cấp/thu hồi NewsManage read, không đổi grants user có sẵn. Cleanup exact staff identity/creator và chỉ key upload mới vắng trong baseline, kiểm mọi text/JSON business column không còn tham chiếu trước DELETE; inventory toàn bucket + digest grants user cũ phải giữ. Không dùng Common/MediaManager generic delete để dọn fixture. Report UUID giữ riêng; lỗi mất upload response không có identity cleanup phải báo FAIL và giữ object chưa rõ ownership. PNG fixture chỉ đọc; JPEG 2x2 embedded do encoder Windows local tạo, không tải file từ Internet.
- `test_common_upload.py`: 14 object mới qua Common single/mixed batch, 1staff UUID được cấp/thu hồi StaffSponsor read/insert; mixed batch phải giữ URL thành công theo input order, SVG single khác batch và WebP preflight không ghi. FileName giả do client gửi không được dùng làm target cleanup; chỉ UUID trả về thuộc folder đã gửi/vắng trong baseline và không có business reference mới được DELETE. Staff cleanup exact ID/username/creator; toàn bucket/grants user cũ giữ, audit/session giữ. Hai request Common/DeleteObject chỉ nhắm object run tạo để kiểm guard DEC-A13 từ chối xóa. Không gọi show/gallery save hay sửa user row. Mất upload response thiếu identity phải FAIL/giữ object chưa rõ ownership, không suy inventory diff là quyền xóa.
- Kết quả FND-02 ngày 20/10/2026: smoke PASS 69 request / 18 link; tên hall đã sửa vẫn được đọc đúng. Xem `.runtime/http-smoke.json`; không suy thành canvas/CRUD end-to-end đã nghiệm thu.
- `test_show_gallery.py`: hiện3show UUID/5object PNG qua Show CMS, source image chỉ đọc. NULL/empty/order/append/reload và duplicate-code rollback; B dùng ảnh gallery từ folder A, C dùng avatar A làm gallery, kiểm clear/delete không làm mất bytes dùng chung. Snapshot Shows/ShowGallery/ShowCategoryMapping cũ và inventory key/ETag/size; cleanup exact newID/code/creator/no schedules, chỉ UUID trả về từ row fixture mới, no-reference text/JSON và readback404. Không cleanup chỉ bằng inventory diff. 02/11 sau DEC-A14 **76check/21HTTP PASS**, fixture sạch/user giữ; FAIL65/18 trước fix giữ ở report UUID. `ShowGalleryTests.cs` hiện18ca true/false/unset × edit/delete ×3role in-memory PASS, không chạy profile remote.
- `test_site_partner.py --browser`: chỉ partner/logo/staff UUID mới, kiểm CRUD/CSRF/validation/paging/escaping/audit, R/U/revoke/no-grant và direct API, duplicate position bị chặn, replace/delete giữ logo còn partner khác dùng. 02/11 sau DEC-A14 **91check/49HTTP +9Chrome PASS**,3partner/2object/1staff+grants sạch; snapshot toàn SitePartners user/grants cũ/fullbucket giữ. Browser orchestration chỉ truyền ID/name fixture cho runner Local/Browser, Chrome cài sẵn/profile UUID, chặn non-loopback; hai error case inject DevTools, save cuối request thật. Profile được xóa sau absolute-path guard; không chạy runner riêng trên ID user. Audit/session giữ, không in credential/cookie/token. Reports UUID FAIL cũ giữ nguyên.
- `test_site_partner_position_isolated.py --deployed`: copy chữ ký/body hai routine đã deploy vào schema `cms_partner_test_<UUID>`, có marker owner;15PASS gồm hidden/self/range/rollback/concurrency. Drop đúng schema sau đối chiếu marker, user SitePartners/SchemaVersions/routines giữ. Candidate test không phải apply; chỉ `apply_site_partner_position.py` theo DEC-A14 mới apply riêng023 sau drift/signature/versions/snapshot. Sau PASS không chạy lại migration hoặc setup/seed.

Ownership của các harness bổ sung ngày 02/11:

- `test_about_ui.py`: staff UUID và grants riêng; kiểm menu/CSRF/quyền/omitted content,
  không gửi About update hợp lệ lên singleton user. So digest About/menu/grants cũ;
  cleanup exact staff username/ID/creator, giữ audit/session.
- `test_content_reads_isolated.py`: schema `cms_content_read_<UUID>` có marker owner,
  clone chỉ schema cần thiết và fixture tự tạo. Kiểm025/replay/signature/visibility/count;
  cleanup schema đúng ownership. `test_content_reads_http.py` chỉ đọc dữ liệu thật,
  so content/versions trước-sau; signed Admin và CMS login chỉ ghi audit/session thường.
- `test_contact_submissions.py`: ba submission tạo bằng SP, staff/grants UUID; mọi update/
  delete chỉ ID mới đúng marker. Fixture recruitment chứa URL javascript để kiểm không
  tạo link và ghi chú dấu nháy/xuống dòng phải giữ như văn bản. Dọn theo marker/ID/creator,
  so ContactSubmissions/Contacts/grants cũ. Không sửa contact footer user để test ghi.
- `test_consultation_local.py`: API5514 và Web5513 chỉ gọi localhost; required Email/CSRF,
  footer và service registration. Dọn exact name/email UUID trên ID lớn hơn baseline;
  so toàn bộ submissions cũ, không gửi email/SMS.
- `test_career_cv_local.py`: tạo article/category recruitment đúng UUID nếu cần và một
  CV DOCX trong bộ nhớ. Chỉ gọi detail/article fixture; invalid/fake/macro/size và valid
  API→CDN→S3→DB→CMS. Chỉ xóa object UUID mới có URL trong submission fixture, vắng baseline
  và không còn tham chiếu nghiệp vụ sau cleanup. So user content/submissions/full bucket;
  mất response chưa có identity không suy inventory diff làm quyền xóa.
- `test_contact_date_isolated.py`: clone routine đang chạy trong schema
  `cms_inbox_date_<UUID>` để tái hiện phần lẻ giây cuối ngày, thử candidate026 riêng.
  11 kiểm tra PASS, schema sạch/user rows/versions/routine giữ. Sau DEC-A20 đã apply
  riêng026 PASS/business11; dùng `--deployed` để kiểm bản đã sửa, không chạy lại chế độ
  tái hiện gap cũ. `apply_contact_date.py` kiểm candidatehash/body/signature/generator/
  version và snapshots trước apply; không full migrate/seed hoặc apply lại sau PASS.
- `test_contact_submissions.py` sau026 đặt CreatedDate chỉ trên ba fixture đúng marker:
  23:59:59,23:59:59.999999 và nửa đêm ngày sau. Kiểm CMS list/KPI/page đúng cùng bộ lọc;
  dọn exact ID/marker như cũ.54check/31HTTP PASS, user forms/Contacts/rights giữ.

- `test_banner_isolated_http.py` theo DEC-A21: namespace `cms_banner_test_<UUID>` có
  marker, clone schema/view và đúng bốn SP banner từ runtime; chỉ grant EXECUTE trên
  tên schema đã escape wildcard cho account app, không table DML. Runtime phụ5520/
  5521 có config private đúng RunId/schema, Chrome profile UUID. Tạo riêng ảnh PNG
  và receipt UUID; không batch lên category user. Kiểm DB sau Chrome save thật và
  signed API với staff/grants mới theo DEC-A22. Dọn process qua handle gốc, staff
  theo ID/username/creator, schema theo marker, revoke đúng grant; ảnh chỉ xóa sau
  drop fixture, xác minh không tham chiếu user và vắng inventory ban đầu, receipt
  CAS đúng key/value Protected. So user banners/categories/versions/rights/DBgrants
  và toàn bucket. Không dùng inventory diff làm quyền xóa object bất kỳ.
- `--concurrency-probe` thêm hai request Insert-only cùng snapshot; chỉ giữ row mutex
  của schema UUID tối đa12giây để quan sát barrier. Không khóa LocalContentMutex của
  ticket_local. Report riêng `banner-concurrency-http*.json`, giữ report FAIL cũ;
  không ghi đè báo cáo tuần tự `banner-isolated-http*.json`. Bản sửa API dùng session
  lock riêng theo schema, không thay SP; kiểm re-read sau chờ và nhả lock sau request.
  Run d7147664d4f04c668c86640ad2847325 ngày03/11 đạt78check/43HTTP+16Chrome/5write
  thật PASS; cả cleanup và user snapshots PASS, không còn schema/config/process phụ.

Lệnh kiểm tra không ghi dữ liệu nghiệp vụ:

```powershell
python -m unittest discover -s Local/Database -p test_smoke_expectations.py
python Local/Database/http_smoke.py
```

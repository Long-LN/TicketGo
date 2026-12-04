# Global Search trên header public

`POST /v1.0/GlobalSearch`, public, JSON PascalCase. Dùng typed client
`IHomePageClient.GlobalSearch`; Web gọi qua `GET /search-global?keyword=...`.
Endpoint mới không bật output cache. Endpoint dropdown show và bộ lọc tại
`/lich-dien` giữ nguyên.

```json
{
  "Keyword": "nhạc kịch",
  "LimitPerType": 5,
  "Type": "ALL"
}
```

`Keyword` bắt buộc, tối đa 200 ký tự, được trim trước khi truy vấn.
`LimitPerType` mặc định 5, hợp lệ từ 1 đến 50. `Type` mặc định `ALL`, cho phép
`ALL`, `SHOW`, `VIDEO`, `NEWS`, `SERVICE`, không phân biệt hoa thường.
API dùng `ValidateModel`/`ValidationFailedResult` hiện có cho lỗi body/model;
service cũng kiểm tra riêng từng field. Lỗi validation trả envelope hiện có
với `EResponseCode.INPUT_EMPTY_OR_INVALID`, khác kết quả tìm kiếm rỗng thành công.

DAO gọi `SP_B2C_GlobalSearch` với 3 IN: `p_Keyword` VARCHAR(200),
`p_LimitPerType` INT, `p_Type` VARCHAR(50); 3 OUT: `p_TotalMatches` INT,
`p_ResponseCode` INT, `p_ResponseMessage` VARCHAR(255).

Response `DataResponsive<GlobalSearchResponseModel>` có `Data.Items` và
`Data.TotalMatches`. Mỗi item giữ 10 cột của SP: `EntityType`, `EntityTypeName`,
`EntityId`, `Title`, `SubTitle`, `ImageUrl`, `DetailUrl`, `ExtraInfo`,
`HighlightText`, `OrderWeight`. `EntityId` và `OrderWeight` là INT; các trường
text không bị giới hạn/truncate theo độ dài mô tả trong spec.

Giữ thứ tự SP và propagate mã/thông điệp downstream, kể cả mã không thành công.
`TotalMatches` là tổng trước khi giới hạn mỗi nhóm; không có phân trang/offset.
Truy vấn dùng helper async hiện có, connection/command timeout 4 giây, deadline
4 giây ở service, truyền cancellation từ Web qua HTTP client đến API và DAO.
Không ghi keyword vào log tham số.

## Web và popup

Controller kiểm tra envelope, dữ liệu và URL rồi trả
`DataResponsive<GlobalSearchViewModel>`. `IsPartial` đánh dấu kết quả không thể
hiển thị do dữ liệu/nhóm/URL không hợp lệ; giữ các item độc lập hợp lệ và tổng
SP. Loại trùng theo cặp `EntityType`/`EntityId`, không loại trùng theo tiêu đề.

- SHOW và NEWS dùng `SlugUrlHelper` để dựng URL chi tiết từ title/ID. Không dùng
  đường dẫn `/show/{id}` và `/tin-tuc/{slug}` thiếu ID do SP đang trả.
- SERVICE giữ CTA hợp lệ; URL fallback `/dich-vu/{id}` được chuyển sang route
  chi tiết hiện tại qua `ServiceDetail`. Không gọi thêm API cho từng kết quả.
- VIDEO dùng `DetailUrl` hợp lệ; không suy diễn video từ trailer show.
- Media dùng `PublicContentUrl` và placeholder hiện có. Liên kết ngoài mở tab
  mới với `noopener noreferrer`. Show chỉ mở chi tiết, không đặt vé trực tiếp.

Popup bỏ toàn bộ seed tĩnh, dùng giới hạn mặc định 5 mỗi nhóm, nhận cả từ khóa
1 ký tự. Có debounce 220 ms, hủy request cũ, bỏ response lỗi thời, loading,
empty, error và partial. Không lọc lại kết quả theo title vì SP tìm cả trường
khác. Title/excerpt được dựng bằng text/DOM, không chèn `HighlightText` như HTML.

## Đối chiếu DB dev ngày 06/10/2026

- SP đã tồn tại, đủ 6 tham số và 10 cột; `OrderWeight` thực tế là INT, khác
  VARCHAR trong spec. Mẫu trả SHOW weight 1, NEWS 3, SERVICE 4.
- Keyword `a`, limit 1, ALL: 3 dòng trả về và tổng 11. Không có kết quả vẫn
  code 1; keyword rỗng/null/khoảng trắng code 0.
- `nhạc`/`nhac` và `Tiến`/`Tien` trả cùng kết quả trong mẫu đã kiểm tra;
  `Tiến` tìm được show theo thông tin giám đốc ngoài tiêu đề.
- `HighlightText` có mẫu text thường dài 499 ký tự. Không coi đây là contract
  cho markup hoặc vị trí từ khóa khớp.
- SP chấp nhận limit 0/51 và type lạ; API kiểm tra range/type trước khi gọi.

**Needs verification:** VIDEO chưa có dòng trong mẫu dev, kể cả keyword `%`;
chưa xác minh URL/video thực tế, điều kiện lọc trạng thái public, thứ tự đầy đủ
và mức chặn limit 50 với đủ dữ liệu. Tài khoản kiểm tra không đọc được thân SP.
Không sửa SP, tạo dữ liệu mẫu hoặc áp bộ lọc Trang chủ cho tìm kiếm toàn cục.

## Kiểm chứng tích hợp

Build `APIs.HomePage` và `WEB.Ticket`, kiểm tra cú pháp JavaScript và diff.
Bộ kiểm tra tạm thời dùng controller/service/client/DAO thực tế với DB dev:
validation body/model, OUT total qua helper async, limit mỗi nhóm, tìm đạo diễn
không dấu, empty và propagation lỗi. Dữ liệu giả lập chỉ dùng trong bộ kiểm tra
để xác nhận đủ 4 nhóm, URL VIDEO/CTA, trùng title/ID, dữ liệu/URL không hợp lệ
và placeholder. Kiểm tra logic DOM popup bao gồm debounce, abort/response cũ,
không cắt 8 kết quả, text an toàn và loading/empty/error/partial.
Chưa kiểm chứng hình thức popup trên trình duyệt hoặc VIDEO thật từ DB.

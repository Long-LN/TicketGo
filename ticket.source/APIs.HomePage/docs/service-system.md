# Public API trang Hệ thống dịch vụ

Các endpoint nằm trong `APIs.HomePage`, version `1.0`, dùng POST JSON PascalCase
và `DataResponsive<T>` hiện có. Không yêu cầu đăng nhập cho nội dung public.

## Nội dung trang và danh sách

`POST /v1.0/GetServiceSystemContent` lấy banner trang `SERVICES` cùng danh sách
dịch vụ. `POST /v1.0/GetServiceSystemList` chỉ lấy danh sách.

```json
{
  "PageIndex": 1,
  "PageSize": 6
}
```

Body `{}` dùng mặc định như trên. `PageIndex` phải lớn hơn 0, `PageSize` từ 1 đến
100. Body thiếu/null, JSON sai và giá trị không hợp lệ dùng
`ValidateModel`/`ValidationFailedResult`, HTTP 200 và `ResponseCode = -600` theo
convention của API hiện có.

Danh sách dùng `PagingResponse<SiteServiceModel>`: `Items`, `TotalRecords`,
`PageIndex`, `PageSize`, `TotalPages`, `HasPreviousPage`, `HasNextPage`. Trang ngoài
phạm vi trả danh sách rỗng thành công, giữ tổng số bản ghi. Sắp xếp theo `Position`
(null cuối danh sách), sau đó `ServiceId`.

Response nội dung trang có `Data.Banners`, `Data.Services` và `Data.IsPartial`.
Hai nhóm giữ envelope riêng. Envelope ngoài thành công nếu ít nhất một nhóm
thành công, kể cả danh sách rỗng. Một nhóm lỗi: `IsPartial = true`; cả hai lỗi:
envelope ngoài trả `EXCEPTION`, vẫn giữ trạng thái lỗi từng nhóm trong `Data`.

## Chi tiết

`POST /v1.0/GetServiceSystemDetail`:

```json
{
  "ServiceId": 1
}
```

ID phải lớn hơn 0. Dịch vụ không thuộc danh sách public trả `DATA_NOT_FOUND`
(`ResponseCode = -404`, `Data = null`), theo envelope hiện có, không đổi HTTP
status sang 404. Lỗi database trả `EXCEPTION`, khác với không tìm thấy dữ liệu.

## Contract dữ liệu đã xác minh

DAO gọi `SP_SiteService_GetAll` không tham số. Result set đã kiểm tra trên database
hiện tại: `ServiceId`, `Position`, `Icon`, `Title`, `Description`, `Content`,
`DetailContent`, `Hotline`, `Zalo`, `HasRegister`, `LinkCta`, `ActionType`.
Không gọi `CMS_SP_SiteService_GetById` hay các procedure quản trị.

SP public trả toàn bộ danh sách nên phân trang ở application layer. Chi tiết
được chọn từ cùng danh sách public theo `ServiceId`; không cần thêm SQL hay SP.
Không giả định ID tĩnh 1–6 của giao diện hiện tại là ID nghiệp vụ trong database.

Banner dùng `SP_Banner_GetActiveByPage` với `p_PageCode = SERVICES`, tái sử dụng
mapping và public model banner hiện có. Các truy vấn async sở hữu connection riêng,
command/connect timeout 4 giây. Nội dung trang tải hai nhóm song song, mỗi nguồn
có deadline 4 giây, aggregate 10 giây và truyền request cancellation. Không bật
output cache cho các endpoint mới để tránh cache lỗi một phần.

Typed client: các phương thức `IHomePageClient.GetServiceSystemContent`,
`GetServiceSystemList`, `GetServiceSystemDetail`; dùng configuration
`APIClient:TicketHomePage`, `HttpClient` và AuthenticationHandler hiện có.

## Phạm vi và phần cần xác minh

- Web `/he-thong-dich-vu` đã gọi `GetServiceSystemContent` ở Controller, dùng
  ViewModel để render banner, dịch vụ và phân trang. Route chi tiết gọi
  `GetServiceSystemDetail`, canonical slug được tạo từ tiêu đề và `ServiceId`.
- `Icon` được phân biệt thành URL ảnh hợp lệ hoặc class Font Awesome solid đang
  có trong Web. Ảnh lỗi dùng placeholder; banner rỗng/lỗi dùng banner dự phòng
  hiện có. Danh sách rỗng thành công khác thông báo lỗi API.
- Thẻ danh sách hiển thị ảnh/icon, `Title`, `Description` và các nút thao tác.
  Không dùng `Content` hoặc `DetailContent` thay thế khi `Description` trống.
- Trang chi tiết hiển thị `Content` trước, `DetailContent` tiếp sau; có thể dùng
  `Description` làm phần giới thiệu. Phần trống được ẩn; các field có nội dung
  sau khi format giống hệt nhau chỉ hiển thị một lần trong trang chi tiết.
- Văn bản thường được encode bằng `TagBuilder` và giữ xuống dòng/dòng trống qua
  CSS `white-space: pre-wrap`. HTML cũ dùng `SanitizePublicHtml`, giữ cấu trúc
  đoạn, `<br>` và danh sách; không tách dòng hoặc loại bỏ HTML để tạo bản text.
- Nút xem chi tiết luôn mở route nội bộ theo `ServiceId`. Hotline/Zalo chỉ tạo
  liên kết khi số hợp lệ; `HasRegister` điều khiển nút/form đăng ký độc lập.
  Web không dùng `LinkCta` hoặc `ActionType` cho phần dịch vụ. Hai field vẫn được
  giữ nguyên trong DTO, Public API và typed client để tương thích dữ liệu cũ.
- Phạm vi hiển thị này áp dụng cho danh sách/chi tiết Hệ thống dịch vụ; Trang chủ
  hiện chưa có khối danh sách dịch vụ và được giữ nguyên theo yêu cầu đã làm rõ.
- Form đăng ký dịch vụ POST về Web `/he-thong-dich-vu/dang-ky`, có antiforgery,
  rồi dùng typed client `SubmitConsultation` và Public API `/v1.0/SubmitConsultation`.
  Tái sử dụng luồng tư vấn `SP_Public_SubmitContactForm` với `FormType = CONSULT_HOMEPAGE`;
  nội dung quan tâm lưu vào `InterestedProject`, email lưu vào `Email` (tối đa 100 ký tự).
  Form dịch vụ bắt buộc cả bốn trường; email vẫn tùy chọn cho form tư vấn footer.
  IP lấy ở Web, không nhận từ form. Popup chỉ mở khi response thành công có
  `SubmissionId > 0`; lỗi giữ thông tin đã nhập. Form không mở ứng dụng email
  và không gửi email thông báo.

# API nội dung Trang chủ

`POST /v1.0/GetHomePageContent` — public, `Content-Type: application/json`.

```json
{
  "ShowLimit": 4,
  "NewsLimit": 3,
  "CategoryID": null
}
```

Body `{}` dùng giá trị mặc định như trên. `ShowLimit` và `NewsLimit` từ 1 đến 12;
`CategoryID` bỏ trống/null hoặc là số nguyên dương. Body thiếu, JSON sai và giá trị
ngoài khoảng được xử lý bằng `ValidateModel`/`ValidationFailedResult` hiện có.

Response dùng `DataResponsive<HomePageContentModel>`, JSON PascalCase:

| Trường trong `Data` | Nguồn hiện có | Ý nghĩa |
| --- | --- | --- |
| `Banners` | `GetActiveBanners` | Banner đang hoạt động, có `Position` để sắp xếp |
| `Shows` | `GetHomeShows` | Chương trình theo limit và danh mục |
| `ShowDetails` | `GetShowDetail` | Dictionary theo ShowID, có đạo diễn và TrailerUrl |
| `News` | `GetLatestNews` | Tin mới theo limit |
| `Partners` | `GetSitePartners` / `SP_SitePartner_GetAll` | Đối tác tiêu biểu đang ACTIVE từ SitePartners, sắp xếp theo DisplayOrder rồi PartnerID |
| `IsPartial` | Tổng hợp trạng thái | Có nguồn thành công nhưng một nhóm hoặc chi tiết chương trình lỗi |

Mỗi nhóm và mỗi phần tử `ShowDetails` giữ envelope `Status`, `ResponseCode`,
`Description`, `Data` của API tương ứng. Trước khi render, kiểm tra `Status = true`,
`ResponseCode = 1` và `Data != null`. Danh sách rỗng thành công khác với nguồn lỗi.
Khóa dictionary trong JSON là chuỗi ShowID, ví dụ `ShowDetails["123"]`.

Envelope ngoài thành công nếu ít nhất một trong bốn nhóm chính thành công, kể cả
nhóm trả danh sách rỗng. Nếu cả bốn nhóm lỗi, envelope ngoài trả `EXCEPTION`, vẫn
giữ `Data` chứa lỗi từng nhóm; `IsPartial = false`. Chi tiết chỉ được lấy cho các
ShowID dương, không trùng trong danh sách ứng viên. Mỗi nguồn danh sách lấy tối đa
`ShowLimit` ứng viên, tổng tối đa `2 × ShowLimit` lượt chi tiết/lịch khi có bổ sung;
danh sách hiển thị và dictionary chi tiết cuối cùng tối đa `ShowLimit` show.

Endpoint mới không bật output cache để tránh lưu response lỗi một phần. Aggregate
dùng các phương thức DAO async, mỗi truy vấn sở hữu connection riêng. Bốn nhóm
chính được tải song song. Chi tiết và lịch của danh sách chính bắt đầu trước khi
chờ nguồn bổ sung; chỉ khởi chạy thêm truy vấn cho ShowID mới. Vẫn dùng các SP hiện có.

Mỗi nguồn có deadline 4 giây qua CancellationToken, connect/command timeout 4 giây và tối
đa 1 giây chờ hủy command của MySqlConnector. Token được truyền cả khi mở connection,
thực thi và đọc kết quả. Aggregate có deadline 10 giây và nhận RequestAborted từ
Controller; chờ query kết thúc/hủy trước khi trả response. Nguồn quá hạn trả envelope
lỗi riêng, nguồn thành công vẫn được giữ, `IsPartial` vẫn phản ánh lỗi từng nguồn.
Deadline hủy hợp tác có thể cộng thêm thời gian driver dừng I/O, đóng connection,
mapping và serialize; connect/command timeout vẫn giới hạn I/O khi token hủy chưa
dừng được kết nối/truy vấn ngay.

Typed client dùng named client riêng `TicketHomePageContent`: attempt timeout
20 giây, total timeout/HttpClient.Timeout 25 giây để dư thời gian hủy query và truyền
response. POST tổng hợp không retry. Các endpoint khác giữ resilience mặc định.
Named client tái sử dụng URL configuration và AuthenticationHandler hiện có.

## Dữ liệu theo mẫu Trang chủ

- Phần đối tác tiêu biểu dùng `SP_SitePartner_GetAll`, không dùng `SP_Sponsor_GetAll`.
  Spec sheet `M08_CMS_TrangChu`, hàng 75 xác nhận SP public không có tham số đầu vào/OUT,
  trả `PartnerID`, `PartnerName`, `LogoUrl`, `WebsiteUrl`, `DisplayOrder`.
  Nhóm `Partners` tham gia tính `IsPartial` và giữ timeout/cancellation như các nguồn khác.
  Web kiểm tra URL logo/website bằng `PublicContentUrl`, hiển thị tên nếu thiếu logo,
  và chỉ tạo liên kết website khi URL hợp lệ. API `GetSponsors` riêng vẫn phục vụ nhà tài trợ.
  Contract tổng hợp đổi nhóm `Sponsors` thành `Partners`; triển khai API và Web/client cùng phiên bản.
  Kiểm tra database development ngày 08/10/2026: SP trả đủ 5 cột trên, DAO/service
  đọc thành công 10 bản ghi. Tài khoản kiểm tra không đọc được định nghĩa SP;
  mô tả bảng của cột `LogoUrl` trong spec vẫn thiếu nhất quán, chưa xác minh được
  SQL bên trong SP. Không tự sửa database hoặc suy diễn việc join SiteSponsors.

Đối chiếu `D:\Ticket_Ticket_Stored_Procedures_Spec.xlsx`, sheet
`⭐ TatCa_StoredProcedures`, các ô `F70`, `F81`, `F86`, `F228`:

- `Shows.TargetAudience` lấy từ `SP_B2C_GetHomeShows`; dùng làm nhãn đối tượng/độ
  tuổi theo nội dung đã nhập, không suy diễn tuổi từ tên hoặc thể loại.
- `Shows.NearestScheduleId` lấy từ cùng SP. Contract của SP chỉ chọn chương trình
  có lịch mở bán tương lai; không dùng ID này hoặc số lịch để suy diễn nhãn trạng
  thái và nút đặt vé trên Trang chủ.
- Aggregate lấy lịch qua `SP_ShowSchedule_GetListForDropdown`, tái sử dụng DTO
  `ShowScheduleDropdownResponse` hiện có. Đã xác minh tham số và dữ liệu thật:
  `p_ShowID`, `p_FromDate`/`p_ToDate` (NULL lấy toàn bộ), OUT `p_ResponseCode`
  (BIGINT), `p_ResponseMessage` (VARCHAR); kết quả có `ScheduleId`, `ShowID`,
  `StartTime`, `EndTime`, `Status`. Không đổi SP hoặc database contract.
- Mỗi show trả thêm `DisplayScheduleId`, `ScheduleStatus`, `ScheduleStatusLabel`,
  `CanBook`. Ưu tiên các lịch chưa diễn theo thứ tự trạng thái `OPEN_SALE`, `READY`,
  `SOLD_OUT`, `CLOSE_SALE`, sau đó chọn lịch sớm nhất trong cùng trạng thái.
  Các lịch cùng thời gian được chọn theo `ScheduleId` để giữ thứ tự ổn định.
  Thời điểm so sánh dùng `DateTime.Now` của backend theo cơ chế thời gian hiện có.
- Nhãn lấy từ trạng thái lịch: `OPEN_SALE` → Đang mở bán, `READY` → Sắp diễn ra,
  `SOLD_OUT` → Hết vé, `CLOSE_SALE` → Đã đóng bán. Không dùng `Shows.Status`
  (trạng thái show) cho nhãn; không tự chuyển trạng thái theo giờ mở/đóng bán hoặc tồn ghế.
- Khi nguồn lịch thành công nhưng không có lịch chưa diễn thuộc bốn trạng thái
  public, ẩn show khỏi Trang chủ và bỏ chi tiết tương ứng khỏi dictionary.
  Bao gồm show không có lịch, tất cả lịch tạm dừng, hoặc chỉ còn lịch đang diễn ra,
  kết thúc/đã hủy. Mã lạ/thiếu khi không có lịch public hợp lệ giữ fallback
  "Trạng thái lịch đang cập nhật", không cho đặt vé và đánh dấu `IsPartial`.
- Nguồn lịch lỗi/timeout hoặc lịch không hợp lệ hiện "Chưa tải được lịch diễn",
  giữ thẻ chương trình và đánh dấu `IsPartial`. Mỗi nguồn lịch dùng deadline 4 giây và
  aggregate 10 giây; không retry hoặc thêm cache.
- Trang chủ ưu tiên danh sách mở bán theo thứ tự SP. Nếu chưa đủ `ShowLimit` và
  không lọc danh mục, bổ sung chương trình sắp công diễn từ `SP_Show_GetUpcoming`,
  loại trùng `ShowID`. Xét lịch của toàn bộ ứng viên nguồn bổ sung trả về (tối đa
  `ShowLimit`), sau đó giới hạn danh sách hiển thị: show không có lịch phù hợp
  không chiếm chỗ của ứng viên hợp lệ phía sau. Thứ tự nguồn chính trước, nguồn
  bổ sung sau được giữ nguyên; fallback khi nguồn lịch lỗi vẫn chiếm một thẻ.
  SP này theo spec dành cho widget
  Homepage; không có tham số danh mục nên không dùng để bổ sung request đã lọc
  `CategoryID`. Nguồn bổ sung lỗi giữ nguyên phần mở bán và đánh dấu `IsPartial`.
- `ShowDetails.TargetAudience` lấy từ `SP_B2C_GetShowDetail`, làm fallback nếu danh
  sách thiếu đối tượng khán giả.
- `ShowDetails.HallNames` là các `HallName` không rỗng của RS2, theo thứ tự
  `StartTime`, loại trùng và khoảng trắng. Web ghép tên rạp để hiển thị địa điểm.
  `NearestHallName` được giữ để tương thích contract cũ có trong model SP sinh
  trong repository. Không dùng `SuitableVenue` (không gian phù hợp) làm địa điểm
  thực tế. Nếu không có tên rạp, UI thông báo đang cập nhật.
- `Banners.BannerType`, `Title`, `VideoUrl` lấy từ `SP_Banner_GetActive`.
  Bản ghi `IMAGE` dùng cho hero; `VIDEO` có URL hợp lệ dùng cho Video highlight.
  Bản ghi cũ không có `BannerType` vẫn được xử lý như ảnh để giữ tương thích.
  Highlight dùng ảnh và tiêu đề của banner/video, ẩn khi không có video hợp lệ;
  không lấy trailer chương trình thay thế.
- Thẻ chương trình chỉ hiện nút đặt vé khi `CanBook = true`: lịch đại diện có
  trạng thái `OPEN_SALE` và chưa đến giờ diễn. Điều hướng dùng helper booking hiện có;
  quy tắc chọn lịch và bán vé vẫn được luồng booking kiểm tra.

DAO chi tiết đọc cả hai result set với timeout và cancellation hiện có. Phiên
bản SP chỉ trả RS1 vẫn hoạt động, danh sách tên rạp bổ sung rỗng.

`GetShowDetail` trả thêm `DisplayScheduleId`, `ScheduleStatus`, `ScheduleStatusLabel`,
`CanBook` như Trang chủ; chi tiết và lịch được tải song song, mỗi nguồn tối đa 4 giây.
Trong aggregate, dùng chung kết quả lịch đã tải nên không truy vấn lịch lần thứ hai.
Nguồn lịch lỗi không làm mất nội dung chi tiết, nhưng không cho đặt vé. Thời gian
hiển thị lấy từ lịch đại diện; khi không có lịch đại diện giữ thời gian SP trả về
trước khi dùng ngày dự kiến. Địa điểm dùng `HallNames` hoặc `NearestHallName` đã xác minh,
không dùng `SuitableVenue`. Trang chi tiết vẫn xem được khi đóng bán, chỉ có nút
đặt vé nếu `CanBook = true`.

Typed client: `IHomePageClient.GetHomePageContent(new
ClientRequest.CircusAPIs.HomePageGetContent())`; sử dụng configuration và
AuthenticationHandler đã đăng ký. Khi tích hợp Web, gọi client ở Controller hoặc
Web service và chuyển dữ liệu đã kiểm tra sang ViewModel.

## Giới hạn và phần cần xác minh

- View Trang chủ đã nhận ViewModel từ HomeController qua endpoint tổng hợp.
- **Đang chờ bên DB sửa và chốt:** danh sách SP bao phủ show `SOLD_OUT` / `CLOSE_SALE`
  chưa diễn. Người dùng đã giao phần này cho bên DB; tiếp tục sửa API/Web độc lập,
  không sửa SP hoặc yêu cầu xác nhận lại để bắt đầu. Chỉ hiển thị các show được
  nguồn public hiện có trả về; cần kiểm chứng lại sau khi DB chốt nguồn danh sách.
- Đọc trực tiếp database development ngày 02/10/2026 xác nhận SP danh sách chính
  không có cột `Status`; nguồn bổ sung trả show `UPCOMING`, gồm một show chưa có lịch.
  Danh mục `SCHEDULE` có `READY`, `OPEN_SALE`, `SOLD_OUT`, `CLOSE_SALE`, `PAUSED`,
  `RUNNING`, `ENDED`, `CANCELED`. Chưa có mẫu dữ liệu lịch đóng bán/hết vé để xác minh
  việc giữ thời gian và địa điểm qua SP chi tiết ở các trạng thái đó.
- **Needs verification:** chạy tích hợp với database thực tế để xác nhận SP và
  dữ liệu đang triển khai. Contract được tái sử dụng từ DAO trong repository.
- **Needs verification:** thời lượng video chưa có trong result set của
  `SP_Banner_GetActive`; chưa hiển thị thời lượng giả. Phân loại khách hàng/đối tác
  cũng chưa có trong contract public đã khảo sát.
- URL media giữ nguyên theo public model hiện có. Phía render cần kiểm tra URL,
  scheme, ảnh dự phòng và dùng `rel="noopener noreferrer"` cho liên kết tab mới.

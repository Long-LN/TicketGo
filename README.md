# TicketGo

- `ticket.cms` chứa CMS, Admin API và CDN.
- `ticket.source` chứa website đặt vé, API công khai và ứng dụng check-in.

Hai solution là `ticket.cms/Ticket.CMS.slnx` và `ticket.source/Ticket.Solution.slnx`. Dùng .NET SDK 10.0.302 theo `global.json`.

## Cấu hình local

1. Trong `ticket.cms/Local`, sao chép `compose.example.yaml` thành `compose.yaml` và đặt `TICKETGO_STORAGE_ACCESS_KEY` cùng `TICKETGO_STORAGE_SECRET_KEY` trong môi trường chạy Compose hoặc `.env` của thư mục Local.
2. Trong `ticket.cms/APIs.CDN/config`, sao chép `appsettings.example.json` thành `appsettings.Development.json`. Điền cùng cặp giá trị vào `Minio.AccessKey` và `Minio.SecretKey` để CDN và trình kiểm tra local dùng chung cấu hình. Nếu chạy profile khác, chuẩn bị thêm file `appsettings` tương ứng từ bản mẫu.
3. Chuẩn bị MySQL local theo `ticket.cms/Local/Database/local_db.py`. Kiểm tra kết nối bằng `python ticket.cms/Local/Check-Readiness.py` trước khi chạy các dịch vụ.

Giữ cấu hình riêng của máy trong các file được Git bỏ qua.

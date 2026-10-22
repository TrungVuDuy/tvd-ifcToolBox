# Hướng dẫn sử dụng IFC Toolbox

[English](user-guide.md)

IFC Toolbox là ứng dụng máy tính gồm bảy công cụ cho tệp IFC: Tối ưu, Định vị, Tách, Gộp, Chuyển
đổi, Ẩn danh và Kiểm tra. Ứng dụng đọc mô hình IFC2X3, IFC4 và IFC 4.3, chạy ngay trên máy của bạn
và không bao giờ sửa tệp bạn mở: mỗi công cụ ghi ra một tệp mới cạnh tệp gốc.

## Cài đặt

Tải về từ trang [Releases](https://github.com/TrungVuDuy/tvd-ifcToolBox/releases):

- **IfcToolbox-setup-win-x64.exe**: cài cho người dùng hiện tại, không cần quyền quản trị, có mục
  trong Start menu và gỡ cài đặt được ở Settings > Apps. Có thể thêm IFC Toolbox vào "Open with"
  cho tệp `.ifc` và `.ids`.
- **IfcToolbox-app-win-x64.zip**: cùng ứng dụng nhưng không cần cài. Giải nén ra bất kỳ đâu rồi
  chạy `IfcToolbox.exe`.

Cần Windows 10 bản 1809 trở lên, 64-bit; không cần cài thêm gì khác. Khi ứng dụng chưa được ký số,
Windows có thể báo đã chặn để bảo vệ máy: bấm **More info**, rồi **Run anyway**.

Ứng dụng hiển thị theo ngôn ngữ của Windows. Để dùng tiếng Việt trên Windows tiếng Anh: vào
**Settings > Languages**, chọn **Tiếng Việt**, rồi bấm **Restart now**.

## Thao tác chung

- **Thêm tệp.** Bấm vào khung nét đứt để chọn tệp, hoặc kéo thả tệp vào đó. Mỗi tệp hiện phiên bản
  IFC (IFC2X3, IFC4, IFC 4.3), ngày sửa và dung lượng. Biểu tượng thùng rác bỏ một tệp, **Bỏ các tệp
  đã nhập** bỏ tất cả.
- **Chạy.** Nút đỏ ở góc dưới bên phải chạy công cụ. Bên trái nút là thông báo còn thiếu gì, đang
  làm gì và mất bao lâu. Việc chạy lâu có thể hủy giữa chừng.
- **Kết quả.** Các tệp đã ghi được liệt kê, kèm nút mở tệp và mở thư mục chứa.
- **Cài đặt.** Giao diện sáng hoặc tối, ngôn ngữ giao diện, bản IfcConvert mà công cụ Chuyển đổi
  dùng, và xóa bộ nhớ đệm.

## Tối ưu IFC

Giảm dung lượng tệp mà không thay đổi nội dung mô hình.

1. Thêm một hoặc nhiều mô hình.
2. **Gộp các thực thể trùng lặp** (bật sẵn) gộp các điểm, hướng, màu… giống hệt nhau, và với **Mọi
   thực thể liên quan** thì gộp cả những gì tham chiếu tới chúng. Không mất dữ liệu.
3. **Làm tròn tọa độ** làm tròn mọi tọa độ đến số chữ số thập phân đã chọn, theo đơn vị của mô hình.
   Cách này tiết kiệm nhiều nhất nhưng hình học xê dịch chút ít: mô hình tính bằng milimét nên giữ
   từ 3 chữ số, tính bằng mét nên giữ từ 6 chữ số.
4. **Giữ số hiệu thực thể cũ** giữ `#123` là `#123`, tiện khi so sánh với tệp gốc.

Kết quả là `<tên>_Optimized.ifc`, kèm dung lượng trước và sau.

## Định vị IFC

Dời mô hình trong không gian, hoặc khai báo vị trí của nó trên bản đồ. Các thẻ phía trên cho biết
mô hình đang ở đâu: hệ tọa độ thế giới, vị trí đặt khu đất và tham chiếu địa lý.

- **Căn theo mô hình khác**: thêm mô hình thứ hai rồi lấy hệ tọa độ thế giới, vị trí đặt khu đất,
  hoặc cả hai của nó. Dùng để các mô hình bộ môn khớp với nhau.
- **Nhập vị trí đặt**: nhập gốc tọa độ mới và góc xoay quanh trục Z cho từng hệ tọa độ.
- **Tham chiếu địa lý** (IFC4 và IFC 4.3): ghi tên hệ tọa độ phẳng (ví dụ `EPSG:32648` cho WGS 84
  / UTM múi 48N, hoặc `EPSG:3405` cho VN-2000 / UTM múi 48N), tọa độ Đông, Bắc và cao độ của gốc mô hình, góc
  xoay của trục x so với hướng Đông, và tỉ lệ. Hình học không bị dịch chuyển.
- **Đổi đơn vị chiều dài**: ghi lại mọi chiều dài theo milimét, centimét hoặc mét. Mô hình giữ
  nguyên kích thước và vị trí.

Các thẻ dưới phần kết quả cho biết tệp mới nằm ở đâu.

## Tách IFC

Ghi một phần của mô hình ra tệp mới.

1. Thêm mô hình và chọn cách tách. Cách nào mô hình không có dữ liệu sẽ bị làm mờ.
2. Đánh dấu nội dung cần tách trên cây:
   - **Tách theo đối tượng**: các sản phẩm, cả một tầng hay cả một lớp, vào một tệp. Cấu trúc không
     gian chứa chúng được giữ kèm.
   - **Tách theo loại**: mọi sản phẩm thuộc các loại đối tượng được đánh dấu, vào một tệp.
   - **Chỉ tách dữ liệu**: toàn bộ mô hình nhưng bỏ hình học. Không cần đánh dấu gì.
   - **Tách theo khu đất / tòa nhà / tầng**: mỗi mục được đánh dấu thành một tệp.
   - **Tách theo công trình / bộ phận công trình** (IFC 4.3): mỗi đường bộ, đường sắt, cầu hay công
     trình thủy, hoặc mỗi bộ phận như phần xe chạy, đường ray, mặt cầu, thành một tệp.
3. Bấm **Tách IFC**.

## Gộp IFC

Gộp nhiều mô hình thành một tệp với một dự án, ví dụ kiến trúc, kết cấu và cơ điện.

1. Thêm từ hai mô hình trở lên, cùng phiên bản IFC. Tệp đầu tiên là tệp gốc: dự án, đơn vị, hệ tọa
   độ và hướng Bắc thực của nó được giữ. Đưa một tệp lên đầu để chọn làm tệp gốc.
2. Tùy chọn:
   - **Hợp nhất khu đất, tòa nhà và tầng trùng tên**: mô hình từng bộ môn xuất riêng thường trùng
     tên tầng nhưng khác GlobalId. Chỉ các phần tử đặt giống hệt nhau mới được hợp nhất, nên không có
     gì bị dịch chuyển.
   - **Chỉ sao chép một lần phần tử có trong nhiều tệp**: phần tử cùng GlobalId trong hai tệp là
     cùng một đối tượng.
   - **Chuyển các tệp dùng đơn vị khác**: mô hình tính bằng mét gộp vào tệp gốc tính bằng milimét
     sẽ được quy đổi trước.
3. Bấm **Gộp IFC**. Kết quả là `<tên tệp gốc>_Combined.ifc`, kèm báo cáo những gì đã hợp nhất, giữ
   riêng, bỏ qua và tạo GlobalId mới.

## Chuyển đổi IFC

Chuyển mô hình bằng IfcConvert của IfcOpenShell (đi kèm bản 0.8.5): glTF (`.glb`), OBJ, Collada,
STEP, IGES, XML, mặt bằng SVG, IFC, xeokit JSON, RDF Turtle và HDF5.

1. Thêm một hoặc nhiều mô hình và chọn định dạng đích.
2. **Lọc theo lớp IFC**: tắt thì chuyển mọi thứ trừ lỗ mở (và không gian với định dạng 3D); bật thì
   liệt kê các lớp trong mô hình để đánh dấu.
3. Tùy chọn: cách đặt tên phần tử, hệ tọa độ dùng, áp vị trí đặt vào hình học, dời mô hình về gốc
   tọa độ. Tùy chọn nào định dạng không hỗ trợ sẽ được bỏ qua.
4. Bấm **Chuyển đổi IFC**. Tệp được ghi cạnh từng mô hình. Nếu IfcConvert có cảnh báo, chi tiết nằm
   trong tệp `.log.txt` cạnh kết quả.

Có thể chọn bản IfcConvert khác trong Cài đặt > IfcConvert.

## Ẩn danh IFC

Xóa thông tin người tạo mô hình, và tùy chọn cả tên sản phẩm, nhãn hiệu, trước khi chia sẻ.

1. Thêm mô hình.
2. **Xóa thông tin người tạo mô hình** xóa lịch sử sở hữu và các loại thông tin được đánh dấu: cá
   nhân, tổ chức, vai trò, địa chỉ, số điện thoại và e-mail, ứng dụng tạo mô hình, phần đầu tệp.
3. **Thay thế tên sản phẩm và nhãn hiệu**: đánh dấu các loại đối tượng trên cây, thêm thành quy tắc,
   rồi sửa văn bản cần tìm và nội dung thay thế. Chọn nơi thay: tên, loại đối tượng, thuộc tính của
   kiểu, thuộc tính của sản phẩm.
4. Bấm **Ẩn danh IFC**. Kết quả kèm nhật ký mọi giá trị đã được thay đổi hoặc xóa.

## Kiểm tra IFC

Kiểm tra mô hình theo các yêu cầu, lấy từ tệp IDS hoặc từ buildingSMART Data Dictionary (bSDD).

**Theo tệp IDS**

1. Thêm mô hình, giữ ô **Tệp IDS**, rồi thêm một hoặc nhiều tệp `.ids` (IDS 1.0). Mỗi tệp hiện số
   đặc tả; tệp không đọc được sẽ báo lý do bằng chữ đỏ.
2. Bấm **Kiểm tra IFC**.

**Theo bSDD** (cần kết nối internet)

1. Thêm mô hình và chọn ô **buildingSMART Data Dictionary**.
2. Chọn từ điển (mặc định là từ điển IFC 4.3), tìm một lớp, ví dụ `wall`, rồi bấm vào kết quả để
   thêm.
3. Đánh dấu những thuộc tính mà mọi đối tượng phù hợp đều phải có. Với lớp IFC, app không đánh dấu
   sẵn mà mở bộ thuộc tính Common để bạn chọn; với từ điển khác, mọi thuộc tính được đánh dấu sẵn.
   **Kiểm tra cả giá trị theo danh sách giá trị cho phép** kiểm tra cả giá trị.
4. Bấm **Kiểm tra IFC**. **Lưu thành IDS…** ghi các yêu cầu đã chọn thành tệp IDS, để dùng lại hoặc
   gửi cho bên lập mô hình.

**Đọc kết quả.** Dòng đầu là kết luận, sau đó mỗi đặc tả một dòng, đặc tả không đạt xếp trước: ✗
không đạt, ✓ đạt, — không áp dụng (mô hình không có đối tượng nào thuộc phạm vi). Mở một dòng để xem
từng đối tượng không đạt với số hiệu, lớp, tên, GlobalId và lý do; tối đa 200 đối tượng mỗi đặc tả.
**Xuất CSV** và **Xuất báo cáo dạng văn bản** ghi ra đầy đủ.

Một đặc tả IDS chỉ áp dụng cho các phiên bản IFC ghi trong `ifcVersion`; đặc tả chỉ ghi `IFC4` sẽ
bị bỏ qua với mô hình IFC 4.3. Phần mô tả phạm vi và lý do lỗi do bộ máy kiểm tra sinh ra nên vẫn
bằng tiếng Anh.

## Dòng lệnh

Các công cụ này cũng chạy được không cần giao diện, dùng cho script và CI: tải
`ifctoolbox-cli-win-x64.zip` từ Releases rồi chạy `ifctoolbox --help`. Xem
[README](../README.md#command-line).

## Khi gặp sự cố

Nếu ứng dụng tự đóng, lý do được ghi trong `%LOCALAPPDATA%\IfcToolbox\crash.log`. Hãy
[báo lỗi](https://github.com/TrungVuDuy/tvd-ifcToolBox/issues) kèm tệp đó và, nếu được, mô hình gây
lỗi hoặc một mô hình nhỏ hơn có cùng lỗi.

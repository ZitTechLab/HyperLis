# HYPERLIS INSTALLER — IMPLEMENTATION PLAN

> **Tài liệu giao nhiệm vụ cho AI coding agent**  
> Ngôn ngữ tài liệu: Tiếng Việt · Ứng dụng mục tiêu: Windows x64 · Trạng thái: kế hoạch kỹ thuật để triển khai  
> **Không được coi demo HTML là bộ cài đã hoạt động.**

## 0. AI AGENT — ĐỌC PHẦN NÀY TRƯỚC

Bạn là kỹ sư phần mềm được giao tạo **HyperLis Setup**, một installer Windows độc lập, có giao diện riêng, chuyển từ logic Inno Setup hiện tại sang **Tauri 2 + Rust**.

**Tài liệu đầu vào cần đọc theo thứ tự:**
1. `HYPERLIS_INSTALLER_IMPLEMENTATION_PLAN.md` — bản đặc tả này, nguồn yêu cầu chính.
2. `HyperLis_Installer_Demo.html` — **nguồn tham chiếu UI/UX**, giữ tinh thần thiết kế, nội dung 6 bước và trải nghiệm tương tác; không tái sử dụng logic giả lập như logic cài đặt thật.
3. `HyperLis_NoDotNet.iss` — **nguồn tham chiếu hành vi legacy** và metadata; phân tích logic, không sao chép các lỗi thiết kế Portable/uninstall hiện có.
4. Nếu có: thư mục publish thực tế của HyperLis, giấy phép chính thức tiếng Việt/tiếng Anh, icon/logo chính thức, tệp phiên bản/changelog và link repository đã được chủ dự án xác nhận.

**Nguyên tắc bắt buộc:**
- Tạo mã nguồn chạy được, build được; không dừng ở bản mockup hoặc mô phỏng tiến trình.
- Không chỉnh sửa source code ứng dụng HyperLis chính nếu không thật sự cần và chưa được yêu cầu.
- Không phụ thuộc .NET runtime **cho installer**. Payload HyperLis hiện là bản `net9.0-windows/win-x64/publish`; việc chính app có cần .NET hay không phụ thuộc cách publish (self-contained/framework-dependent). Kiểm tra thực tế, không đoán từ tên file `NoDotNet`.
- Ưu tiên giữ nguyên giao diện và hành trình 6 bước của demo. Mọi thay đổi hành vi phải có lý do và được ghi trong tài liệu triển khai.
- Cấm đưa vào bộ cài hành vi tự tắt Defender, thêm exclusion AV, tắt UAC hoặc thực thi lệnh tải từ internet không xác minh.
- Tuyệt đối không xóa toàn bộ thư mục do người dùng chọn nếu chưa chứng minh tất cả file trong đó do installer quản lý.
- Không hardcode đường dẫn máy phát triển `E:\\GGAI\\Design\\...` trong source bản phát hành.
- Nếu thiếu tài sản/đầu vào quan trọng (giấy phép chính thức, logo, payload thực, URL GitHub), dùng placeholder được đánh dấu rõ và liệt kê mục cần chủ dự án cung cấp; không tự sáng tác văn bản pháp lý.
- Dùng **API thật theo phiên bản Tauri 2**, xác minh package version ở môi trường triển khai; không đoán tên API/permission.

---

## 1. BỐI CẢNH & MỤC TIÊU

### 1.1. Trạng thái hiện tại

`HyperLis_NoDotNet.iss` chứa những thông tin đã xác nhận:

| Thuộc tính | Giá trị legacy |
|---|---|
| Product | HyperLis |
| Publisher | `Zit's Tech Lab` |
| Main executable | `HyperLis.exe` |
| Version trong script | `Official 1.0.7` (giá trị lịch sử, **không mặc định là bản mới nhất**) |
| Inno Setup AppId | `{C782B766-3197-40D9-940E-336D08035D19}` |
| Default standard directory | `{autopf}\\HyperLis` (thường là Program Files) |
| Compression | LZMA + SolidCompression |
| Privileges | `admin` cho cả 2 chế độ cũ |
| Payload | Toàn bộ nội dung `...\\net9.0-windows\\win-x64\\publish\\*`, đệ quy |
| Shortcut | Start Menu, Desktop theo tùy chọn |
| Post install | Tùy chọn launch app |
| Legacy Portable | Tạo `.portable`, xóa `unins000.exe` và `unins000.dat` |

**Các bất cập phải sửa:** Portable cũ vẫn có thể tạo shortcut, vẫn gọi gỡ phiên bản Standard; xóa file uninstaller không bảo đảm gỡ hết registry uninstall; kết quả uninstall cũ chưa được kiểm tra chặt; không có rollback có kiểm soát.

### 1.2. Deliverables

1. **`HyperLis_Setup.exe`**: một file phát hành dễ phân phối; chứa hoặc có cách truy cập payload HyperLis theo chiến lược đã quyết định, không yêu cầu cài runtime .NET cho chính installer.
2. **`HyperLis_Uninstall.exe`** (Standard): được cài kèm và hoạt động độc lập, không phụ thuộc vào installer gốc còn tồn tại.
3. Project source: frontend Tauri, Rust install engine, build scripts, i18n, manifest và tests.
4. README hướng dẫn build, ký số (nếu có chứng chỉ), phát hành, test và xử lý sự cố.
5. Bảng kiểm thử/QA với kết quả chạy trên Windows thật hoặc Windows VM.

### 1.3. Phạm vi

**MVP bắt buộc:** 6 bước UI, Standard Install, Portable Extract, nhận diện bản cài cũ, Update/Repair từ local payload, shortcut, Windows uninstall registration, progress thật, validate dữ liệu, log, cancel an toàn, launch, link external, i18n.

**Sau MVP:** signed release pipeline, kiểm tra bản cập nhật online, tải delta package, theme switcher, tùy chọn silent deployment, telemetry opt-in (nếu thực sự cần và có chính sách riêng).

**Ngoài phạm vi MVP:** sửa Windows tweaks của HyperLis, sửa app HyperLis, tạo trình phân vùng/format ổ đĩa, chỉnh Defender, cài driver hoặc service nếu payload không yêu cầu.

---

## 2. UI/UX — PHẢI BÁM SÁT DEMO

### 2.1. Concept

- Hình nền phủ toàn màn hình **xanh biển nhạt → xanh dương**, các dải sóng mềm giống phong cách Windows Setup trong hình mẫu.
- Cửa sổ cài đặt nằm giữa, **frosted glass / translucent**; bo góc vừa phải, shadow nhẹ, viền tinh tế.
- Top bar: Back, tên **HyperLis Setup**, Close.
- Khung nội dung: heading lớn, mô tả ngắn, vùng thao tác chính, footer Next/Back.
- Thanh chỉ thị **6 bước** ở đầu nội dung.
- Hiệu ứng chuyển bước mượt (fade/slide nhẹ ~180–300 ms), tuân thủ `prefers-reduced-motion`.
- Font Windows-friendly như Segoe UI Variable/Segoe UI; icon dạng outline nhất quán.
- Nội dung phải dùng i18n, không nhúng song ngữ vào từng component.
- Giữ đầy đủ tương tác chuột, bàn phím và focus-visible; không gây chói/lóa khi overlay trên nền sáng.

**Ghi chú kỹ thuật:** `backdrop-filter: blur(...)` tạo blur đối với nội dung phía sau trong cùng bề mặt web. Nếu làm cửa sổ trong suốt để thấy desktop thực, phải kiểm tra khả năng compositor/Windows WebView2 và phương án fallback; không đánh đồng CSS blur với acrylic system-wide. Nền sóng có thể render bằng CSS/SVG đóng gói offline; không tải ảnh từ CDN lúc chạy.

### 2.2. Kích thước và responsive

- Target tham khảo: dialog ~760–860 px rộng, ~540–640 px cao; co giãn cho màn hình 1366×768 và DPI 125–200%.
- Bảo đảm không cắt mất CTA, nội dung license cuộn riêng, tab/focus nhìn thấy được.
- Không cần full-screen mode mặc định, nhưng có thể phủ nền trong chính window và trung tâm hóa dialog theo concept.

### 2.3. Hành trình 6 bước (nguồn UI: demo HTML)

#### B1 — Select Language
- Tùy chọn: **Tiếng Việt**, **English**.
- Lưu trong state của phiên cài đặt; thay đổi toàn bộ copy và accessibility labels ngay lập tức.
- Mặc định: tiếng Việt hoặc detect locale, nhưng luôn cho đổi thủ công.
- Back disable ở trang đầu; Next sang giấy phép.

#### B2 — License Agreement
- Nội dung **VI/EN tương ứng ngôn ngữ đã chọn**.
- Vùng license scroll độc lập; checkbox **“Tôi đã đọc và đồng ý”** / **“I accept…”**.
- Chưa tick → Next disabled.
- **Không sử dụng license mẫu trong demo làm điều khoản chính thức.** Nạp từ `assets/licenses/vi.md` và `en.md` được chủ dự án chấp thuận. Nội dung/source version có thể kiểm tra bằng hash hoặc metadata.
- Hiển thị link nội dung mở rộng nếu cần; không được tự đưa ra tuyên bố quyền sở hữu không có căn cứ.

#### B3 — Install Mode
- **Standard Install**: cài ứng dụng, shortcut tùy chọn, thông tin uninstall, update/repair.
- **Portable**: chỉ giải nén + marker `.portable`, không Registry, shortcut hay uninstall; không đụng Standard hiện hữu.
- **Update / Repair**: kiểm tra bản Standard đã cài; version check; cho chọn Update khi payload mới hơn, Repair khi cần sửa bản hiện tại; nếu không có Standard, hiển thị cảnh báo và hướng dẫn quay về Standard, không tự đoán vị trí.
- Sử dụng card tương tác với icon, trạng thái selected rõ ràng, thông tin ngắn gọn.

#### B4 — Destination / Options
- Standard: mặc định vào `Program Files\\HyperLis` (lấy qua Windows Known Folders/API, **không nối đường dẫn cố định theo chuỗi**).
- Portable: mặc định thư mục người dùng có quyền ghi hoặc vị trí do người dùng chọn, ví dụ `Documents\\HyperLis-Portable`; không tự động chọn `Program Files`.
- Update/Repair: tự đọc đường dẫn cài đặt hợp lệ từ Registry/manifest, hiển thị read-only hoặc cho đổi bằng thao tác tìm kiếm bản cài đã xác minh.
- Browse dùng native folder picker nếu được hỗ trợ; có thể sửa đường dẫn trực tiếp.
- Standard có checkbox Desktop shortcut và Start Menu shortcut; Portable ẩn/disable toàn bộ shortcut.
- Trước khi cho tiếp tục: validate root drive, symlink/reparse-point, quyền ghi, free space, path conflict, đang có HyperLis.exe chạy, trùng lắp thư mục Standard/Portable.
- Hiển thị dung lượng payload, dung lượng cần thiết, vị trí cuối và tóm tắt mode.

#### B5 — Installation Progress
- **Phải là tiến trình thật do Rust engine phát**, không dùng `setInterval` giả như HTML demo.
- Trạng thái: validating → verifying payload → preparing staging → extracting → verifying extracted files → committing → shortcuts/registry → finalizing.
- Progress % dựa trên bytes/files thực tế hoặc progress stage có trọng số xác định; không hiển thị 100% trước khi commit xong.
- Hiển thị file/tác vụ hiện hành (đã sanitize path), tổng bytes/files nếu có, lỗi cụ thể.
- Disable Back khi transaction đang commit. Close/Cancel mở hộp xác nhận, chỉ hủy ở checkpoint an toàn, cleanup staging.
- Lỗi: có màn hình Error với **Retry / Back / View log**; không chuyển sang “Thank You” khi thất bại.
- Khi thành công, chuyển B6.

#### B6 — Thank You / Finish
- Heading cám ơn, trạng thái thành công, tên bản cài và vị trí.
- Checkbox **“Mở HyperLis ngay”** mặc định bật; người dùng được bỏ tick để mở sau.
- External buttons/links:
  - **User guide:** `https://tuanhaii26.github.io/HyperLis_Documentation/`
  - **Fanpage:** `https://www.facebook.com/ZitTechLab`
  - **GitHub:** `https://github.com/ZitTechLab/HyperLis` (**URL đang dùng trong demo, cần xác nhận repository chính thức trước release**); CTA “View Source / Star / Fork”, **không gọi Star là Vote**.
- Khi click external link, mở bằng browser hệ thống với URL allowlist cố định và scheme `https`.
- Finish: nếu tick launch, khởi chạy bản HyperLis vừa được cài và chỉ báo thành công khi OS đã chấp nhận yêu cầu launch; sau đó đóng installer. Nếu không tick, chỉ đóng installer.
- Đường dẫn launch bắt buộc lấy từ manifest/result đã xác minh, **không lấy trực tiếp chuỗi input chưa validate**.

---

## 3. KIẾN TRÚC ĐỀ XUẤT

```text
hyperlis-installer/
├── README.md
├── HYPERLIS_INSTALLER_IMPLEMENTATION_PLAN.md
├── package.json
├── src/                         # HTML/CSS/TypeScript or React/Vite
│   ├── app/                     # Wizard state machine
│   ├── components/              # Titlebar, GlassPanel, ModeCard, ProgressBar
│   ├── steps/                   # Language, License, Mode, Location, Install, Finish
│   ├── i18n/                    # vi, en dictionaries
│   ├── styles/                  # Wallpaper waves, glass, transitions, responsive
│   └── bridge/                  # typed Tauri command/event wrappers
├── src-tauri/
│   ├── tauri.conf.json
│   ├── capabilities/            # least-privilege allowlists
│   ├── src/
│   │   ├── main.rs / lib.rs
│   │   ├── commands.rs          # UI -> backend commands
│   │   ├── installer/           # mode orchestration and transaction
│   │   ├── payload/             # archive handling, manifest, integrity
│   │   ├── windows/             # known folders, shortcuts, registry, UAC
│   │   ├── upgrade/             # detection, migration, repair
│   │   ├── uninstall/           # safe owned-files removal
│   │   └── logging/             # structured installation logs
│   └── resources/               # offline assets + bundled payload if selected
├── assets/
│   ├── licenses/vi.md
│   ├── licenses/en.md
│   └── graphics/
├── packaging/
│   ├── make-payload.ps1
│   ├── make-installer.ps1
│   └── release-manifest.example.json
└── tests/
    ├── unit/
    ├── integration/
    └── windows-vm/
```

### 3.1. Frontend
- Tauri 2 + Vite + TypeScript (React optional, chỉ dùng nếu project hiện có đã dùng).
- Strongly typed wizard state: `language`, `licenseAccepted`, `mode`, `destination`, `shortcuts`, `detectedInstall`, `installStatus`, `progress`, `launchAfterFinish`.
- Chuyển bước theo **state machine**, không dùng random DOM manipulation.
- Typed commands và typed progress event; hiển thị lỗi không làm rò thông tin nhạy cảm từ log.

### 3.2. Rust backend

**Gợi ý interface logic** (pseudocode, không nhất thiết là API Rust/Tauri có sẵn):

```text
get_system_info() -> OSInfo
get_existing_installations() -> ExistingInstall[]
get_default_destination(mode) -> Path
validate_install_options(options) -> ValidationResult
inspect_payload() -> PayloadInfo
start_install(options) -> JobId
request_cancel(job_id) -> Result
get_install_result(job_id) -> InstallResult
launch_installed_app(verified_install_id) -> Result
open_approved_external_link(link_id) -> Result
```

**Event:**

```text
install-progress: {
  jobId, phase, completedBytes, totalBytes,
  completedFiles, totalFiles, percent, currentItem
}
install-finished: { jobId, mode, installPath, version }
install-failed: { jobId, errorCode, userMessage, logPath }
```

- Không nhận command shell tự do từ frontend. Chỉ nhận typed options và validate lại tại Rust.
- Một installer job tại một thời điểm; guard chống double click/re-entrant calls.
- Không trust payload path, destination, metadata/version từ giao diện.

---

## 4. PAYLOAD & BUILD

### 4.1. Đầu vào

- Builder nhận `--publish-dir` hoặc environment variable chỉ đến thư mục đã publish HyperLis.
- Bao gồm **tất cả file/thư mục** từ publish tree, giữ relative path, không bỏ DLL/assets tùy tiện.
- Kiểm tra có `HyperLis.exe` và file entry bắt buộc.
- Build phải fail rõ ràng nếu payload không tồn tại, thiếu file, trùng path không hợp lệ hoặc không đọc được.

### 4.2. Định dạng đóng gói

- Chọn một định dạng offline xác định (ZIP hoặc tar+zstd, v.v.), có thư viện Rust phù hợp; đừng khẳng định phải giống Inno LZMA.
- `payload archive` + `manifest.json`: product ID, version chuẩn SemVer riêng, build ID, architecture, danh sách file (relative path, size, SHA-256), checksum tổng archive.
- Artifact cuối phải có cách truy cập payload **offline**. Nếu Tauri stock bundler sinh executable+resources thay vì một file duy nhất, dùng bootstrapper/packaging stage rõ ràng để đạt yêu cầu `HyperLis_Setup.exe` duy nhất; **không mặc định Tauri installer stock đã là custom installer như mong muốn**.
- Có thể dùng bootstrapper Rust nhỏ để nhúng payload+UI resources và chạy Tauri application; nếu cần WebView2 trên máy đích, chọn chiến lược runtime hợp lệ (detect/install với consent hoặc chế độ offline kèm runtime), ghi rõ tradeoff về dung lượng.

### 4.3. Kiểm tra an toàn

- Xác minh archive SHA-256 trước giải nén.
- Bảo vệ Zip Slip/path traversal (`../`, absolute path, alternate streams, symlink không an toàn).
- Không cho archive ghi ra ngoài staging/destination được chuẩn hóa.
- Giới hạn tỉ lệ nén/size/number of files để tránh archive bomb nếu payload bị thay thế.
- Không thực thi mã nhúng trong archive ngoài `HyperLis.exe` lúc người dùng chọn launch.
- Ký số Windows release nếu team có chứng chỉ; checksum không thay thế cho trust/signature khi payload đến từ nguồn bên ngoài.

---

## 5. INSTALLATION ENGINE — HÀNH VI CHI TIẾT

### 5.1. Standard Install

1. Validate quyền, không gian, version và process đang chạy.
2. Nếu cần elevation: yêu cầu UAC **đúng thời điểm ghi vào Program Files/HKLM**, không bắt Portable nâng quyền vô cớ.
3. Extract tới staging folder nằm cùng volume với destination nếu có thể, verify toàn bộ.
4. Nếu có bản cũ: backup metadata và file do installer quản lý; đóng app theo yêu cầu người dùng, không tự kill ngầm.
5. Commit theo chiến lược atomic rename/swap khi có thể; xác định rollback point.
6. Tạo shortcuts theo checkbox (qua Windows Shell API/COM hoặc thư viện đã xác minh).
7. Cài `HyperLis_Uninstall.exe`; lưu **owned-file manifest** và install metadata.
8. Đăng ký Apps & Features ở nhánh Uninstall thích hợp cho phạm vi machine/user: `DisplayName`, `DisplayVersion`, `Publisher`, `InstallLocation`, `UninstallString`, `DisplayIcon`, v.v.
9. Verify `HyperLis.exe` trong thư mục đích, ghi log/result; chỉ báo success sau khi hoàn tất.

### 5.2. Portable

1. Chỉ validate destination có quyền ghi; **không cần UAC nếu vào thư mục bình thường**.
2. Không gỡ / không cập nhật / không thay đổi dữ liệu của bản Standard.
3. Extract tới staging, verify, commit, tạo `.portable` **nếu ứng dụng HyperLis thực sự đọc marker này**; nếu không, chỉ xem marker như metadata hoặc cần kiểm chứng tích hợp.
4. Không shortcut, không service, không Registry install/uninstall, không Start Menu.
5. Không viết sang thư mục khác ngoài phạm vi được người dùng cấp quyền, ngoại trừ temp/log thông thường đã thông báo.
6. Nếu destination có dữ liệu không thuộc HyperLis: **cảnh báo và không xóa/overwrite**; chỉ cho overwrite khi xác minh đây là bản Portable HyperLis và có kế hoạch backup/rollback.

### 5.3. Update / Repair

- **Chỉ cho phép khi phát hiện bản Standard hợp lệ** (Registry legacy Inno hoặc manifest mới).
- `Update`: so sánh phiên bản thực tế với version của payload; không downgrade im lặng, hỏi xác nhận trước khi downgrade.
- `Repair`: phát hiện file bị thiếu/sai hash, ghi lại file thuộc HyperLis; **không xóa user data/settings/license**.
- Nếu chương trình đang chạy: yêu cầu đóng và retry, hoặc lên lịch thay thế file sau reboot theo hướng phù hợp; không ngầm terminate.
- Nếu cập nhật từ Inno cũ:
  - Dùng AppId legacy `{C782B766-3197-40D9-940E-336D08035D19}` để **phát hiện** bản cài.
  - Trước khi gọi legacy uninstaller, xác nhận path và exe, sao lưu dữ liệu thiết lập liên quan, cân nhắc thứ tự migration.
  - Kiểm tra **exit code** thực tế; khi lỗi không ghi đè mù quáng.
  - Tránh có hai mục Apps & Features và shortcut mồ côi.
  - Tạo integration test cho bước migrate và rollback.
- Đề xuất **không uninstall bản cũ trước khi bản mới được verify và backup**.

### 5.4. Uninstall

- `HyperLis_Uninstall.exe` xóa **chỉ các file thuộc manifest installer** và shortcut/registry do installer tạo.
- Cho tùy chọn giữ/xóa dữ liệu người dùng **chỉ khi nhận diện vị trí dữ liệu chắc chắn**, mặc định giữ.
- Nếu file bị lock, báo rõ tình trạng và cho retry/reboot nếu cần.
- Không dọn toàn bộ thư mục ngoài kiểm soát, không xóa file mới do người dùng thêm.
- Test `UninstallString` chạy được cả khi `HyperLis_Setup.exe` đã bị xóa khỏi Downloads.

### 5.5. Transaction / rollback

```text
Preflight -> Verify payload -> Extract to staging -> Verify files
        -> Backup owned old files/metadata -> Commit
        -> Write shortcuts/registry -> Verify installation -> Success

Failure before commit: remove staging, keep old installation intact.
Failure during/after commit: rollback backed-up owned files, shortcuts,
registry and manifest where feasible; report any recovery action required.
```

- Log mỗi phase và transaction ID để recovery.
- Xử lý mất điện/crash: phát hiện staging/backup chưa hoàn tất ở lần chạy kế tiếp, đề xuất resume/rollback theo trạng thái đã lưu.
- Không để màn hình hoàn tất khi uninstaller/metadata đăng ký thất bại ở mode Standard.

---

## 6. SECURITY & PRIVILEGES

- Tách quyền theo công việc: UI chạy user thường, thao tác cần quyền cao dùng elevated helper có command protocol giới hạn, hoặc giải pháp elevation đã kiểm chứng tương đương.
- Nếu sử dụng helper, phải xác minh path/identity/job authorization, tránh việc UI tùy ý yêu cầu helper xóa/ghi bất kỳ file hệ thống nào; giới hạn helper theo nhiệm vụ cài đặt đã validate.
- Command allowlist, URL allowlist; không cho frontend cấp executable/path tùy ý cho `launch`.
- Registry: chỉ thao tác key của HyperLis; không can thiệp policy bảo mật Windows.
- Khuyến nghị CSP nghiêm ngặt; **không tải JS/CSS từ CDN**, không cấp shell permissions toàn cục trong Tauri capabilities.
- Logging không in thông tin cá nhân/secret/license key; không thu telemetry nếu người dùng chưa chấp nhận và chưa có chính sách rõ.
- Kiểm tra quyền tạo file, ACL và symlink/reparse point trước và trong quá trình commit để giảm TOCTOU.

---

## 7. I18N & LEGAL

- File riêng `vi.json`, `en.json`; mọi string hiển thị thuộc localization dictionary.
- License: Markdown/text phiên bản chính thức VI và EN, biên tập bởi chủ dự án.
- Nếu thiếu license chính thức, installer chỉ phục vụ phát triển/demo; **không phát hành bản production có license placeholder**.
- Legal name dùng `Zit's Tech Lab` trong metadata theo `.iss`; spelling/thương hiệu hiển thị như `Zịt's Tech Lab` cần được chủ dự án xác nhận trước khi phát hành.
- License của dự án có thể là **source-available**; không tự gọi open-source nếu quyền sử dụng thương mại còn hạn chế.

---

## 8. KẾ HOẠCH TRIỂN KHAI CHO AI (CẦN ĐI ĐÚNG THỨ TỰ)

### Phase 0 — Audit & quyết định kỹ thuật
- [ ] Đọc HTML demo + ISS + thư mục payload (nếu đã có).
- [ ] Liệt kê source facts, assumptions, blockers.
- [ ] Kiểm tra Tauri 2 API, WebView2 deployment, Windows packaging API, elevation strategy.
- [ ] Chốt **single EXE strategy**, archive format và uninstaller design.
- [ ] Xuất `docs/architecture.md`, `docs/decisions.md`.

### Phase 1 — Scaffold + UI pixel-consistent
- [ ] Tạo Tauri 2 + TypeScript project, khởi chạy trên Windows.
- [ ] Chuyển wallpaper SVG/CSS và glass UI từ HTML demo.
- [ ] Tạo 6 step components + state machine + i18n VI/EN.
- [ ] Hoàn thành keyboard navigation, responsive, reduced-motion.
- [ ] Mock Rust bridge chỉ trong development; production tuyệt đối không báo success giả.

### Phase 2 — Payload pipeline + core engine
- [ ] Build manifest + archive từ `--publish-dir`.
- [ ] Implement payload validation/integrity/path security.
- [ ] Implement staging extract + verified progress events.
- [ ] Implement actual Portable extraction trước, không Registry.
- [ ] Test thực tế trong VM và test cancel/failure.

### Phase 3 — Standard & uninstall
- [ ] Implement elevation cho các bước cần quyền.
- [ ] Implement shortcut creation, install manifest, registry uninstall.
- [ ] Ship `HyperLis_Uninstall.exe`; test complete uninstall/keep userdata.
- [ ] Test interrupted setup, rollback, file-lock conditions.

### Phase 4 — Legacy migration + Update/Repair
- [ ] Detect Inno AppId + existing path + version.
- [ ] Repair missing/corrupt files, verify results.
- [ ] Update/migration với backup và strict exit-code checks.
- [ ] Prevent duplicate uninstall entries và dữ liệu bị mất.

### Phase 5 — Polish + packaging + release QA
- [ ] Polish animation và logo theo visual reference.
- [ ] Bundle thành **single downloadable EXE**; nếu kỹ thuật không đáp ứng hãy ghi rõ giới hạn thay vì giả vờ thành công.
- [ ] Build release x64, smoke test trên Windows sạch (không có dev dependencies).
- [ ] Kiểm tra link docs/fanpage/github và license chính thức.
- [ ] Ký code nếu có cert; tạo SHA-256, release notes.
- [ ] Cập nhật README + QA report.

**Quy tắc bàn giao theo phase:** agent phải liệt kê file đã tạo/sửa, lệnh build/test, kết quả thật và phần chưa hoàn thành. Không đánh dấu checkbox hoàn thành khi chỉ có code chưa chạy kiểm chứng.

---

## 9. ACCEPTANCE CRITERIA (DEFINITION OF DONE)

### UI
- [ ] Sáu bước đúng thứ tự B1→B6; Back/Next/Close xử lý theo trạng thái.
- [ ] VI/EN đổi ngay và license tương ứng.
- [ ] Không qua B2 khi chưa đồng ý license.
- [ ] Glass blur, blue wave background, title bar và progress giống concept demo.
- [ ] Không bị cắt UI trên 1366×768 và scaling 125/150/200%.

### Functionality
- [ ] Setup mở trên Windows x64 sạch, installer không yêu cầu .NET runtime.
- [ ] Standard tạo được `HyperLis.exe`, shortcut theo chọn lựa và Apps & Features entry.
- [ ] Portable giải nén chạy được, không tạo uninstall Registry/shortcut, không động đến Standard.
- [ ] Update/Repair xác minh bản Standard trước khi tiếp tục, bảo toàn settings và user data.
- [ ] B5 tiến trình thật, file và phần trăm khớp installation job.
- [ ] Uninstaller xóa đúng file do bộ cài quản lý, không xóa file của người dùng.
- [ ] Cancel/failure dọn staging, không làm mất bản đang hoạt động.
- [ ] Màn hình thành công chỉ hiện khi installation thật sự thành công.
- [ ] Checkbox Launch vận hành đúng, links mở browser ngoài an toàn.
- [ ] Single `HyperLis_Setup.exe` có thể phát hành cùng checksum và build reproducible ở mức hợp lý.

### Test matrix

| Scenario | Expected |
|---|---|
| Clean Standard install | File, shortcuts, uninstall đúng |
| Clean Portable extract | Chỉ copy payload, không Registry/shortcut |
| Portable khi Standard đã có | Standard không bị thay đổi |
| Repair file bị xóa | Khôi phục đúng file, giữ user files |
| Update từ version cũ | Xác minh và nâng cấp an toàn |
| Update từ Inno legacy | Migration kiểm soát, không duplicate Registry |
| Install vào folder không có quyền | UAC/validation rõ ràng |
| Hết dung lượng giữa chừng | Failure + rollback/cleanup |
| HyperLis đang chạy | Yêu cầu đóng, không kill im lặng |
| Mất điện/crash giữa commit | Detect transaction dang dở, repair/rollback |
| File trong payload bị sửa | Chặn khi hash không khớp |
| Archive chứa `../` | Chặn path traversal |
| Cancel giữa extract | Không để trạng thái nửa cài đặt |
| Uninstall với user files bổ sung | Giữ nguyên user files |
| No WebView2 on target | Có giải pháp được mô tả và test |
| Locale Vietnamese/English | Copy và license chính xác |

---

## 10. THÔNG SỐ / TÀI NGUYÊN CẦN XÁC NHẬN

Chỉ hỏi người dùng khi thật sự chặn việc build/phát hành; trong lúc đó vẫn triển khai với placeholder có đánh dấu.

| Thông tin | Giá trị hiện tại | Trạng thái |
|---|---|---|
| Main executable | `HyperLis.exe` | Từ ISS |
| Legacy AppId | `{C782B766-3197-40D9-940E-336D08035D19}` | Từ ISS; để detect bản cũ |
| Publisher | `Zit's Tech Lab` | Từ ISS |
| App version | `Official 1.0.7` | Giá trị cũ, **cần cập nhật** |
| Payload path | CLI `--publish-dir` | Cần thư mục publish thực tế |
| App architecture | `win-x64` | Từ ISS |
| Official license VI | Chưa cung cấp trong 2 file | Bắt buộc cho release |
| Official license EN | Chưa cung cấp trong 2 file | Bắt buộc cho release |
| Docs | `https://tuanhaii26.github.io/HyperLis_Documentation/` | Có trong demo |
| Fanpage | `https://www.facebook.com/ZitTechLab` | Có trong demo |
| GitHub | `https://github.com/ZitTechLab/HyperLis` | Có trong demo, xác minh repo |
| Logo/icon chính thức | Chưa cung cấp file asset riêng | Có thể dùng placeholder khi dev |
| Signing certificate | Chưa xác định | Không ngăn dev build |

---

## 11. OUTPUT FORMAT AI PHẢI TRẢ VỀ KHI THỰC HIỆN

Sau khi đọc tài liệu, AI coding agent **bắt đầu triển khai thực tế**, không chỉ lập lại kế hoạch. Trong mỗi lần bàn giao:
1. Nêu phase đang thực hiện và mục tiêu đã đạt.
2. Ghi danh sách các file được tạo/sửa + giải thích ngắn.
3. Ghi lệnh chạy dev, lệnh build release, và test đã thực thi (kèm output hoặc lỗi thực tế).
4. Ghi rõ tính năng **real** hay **mock**; tuyệt đối không gọi simulated extraction là installation thực.
5. Ghi các vấn đề còn lại, ưu tiên cao nhất, và bước thực hiện tiếp theo.
6. Không sửa sản phẩm HyperLis hiện hữu hoặc tạo tác vụ nguy hiểm ngoài phạm vi nếu chưa được yêu cầu.

### Prompt khởi động đề xuất cho agent

> Hãy đọc toàn bộ `HYPERLIS_INSTALLER_IMPLEMENTATION_PLAN.md`, `HyperLis_Installer_Demo.html` và `HyperLis_NoDotNet.iss`. Đây là dự án xây dựng **HyperLis Setup** riêng bằng **Tauri 2 + Rust**, không phải chỉnh sửa HyperLis chính. Trước tiên audit source, tạo scaffold project và hiện thực UI sáu bước bám sát demo. Sau đó triển khai Rust installation engine đúng theo các phase của plan, với payload thật, Standard/Portable/Update-Repair, progress events, uninstaller và rollback. Không dùng progress giả ở production. Báo cáo file đã tạo, lệnh build/test thực tế và phần còn thiếu sau mỗi phase. Với lựa chọn packaging single EXE và Win elevation, hãy kiểm tra khả thi và ghi lại quyết định kỹ thuật thay vì tự giả định.

---

**End of specification.**

# Sales Orders — Feature Document (App)

## Update — 2026-09-11: thêm nút "Ghi sổ" trên danh sách

Theo yêu cầu, mirror y hệt SalesReturn cùng ngày (xem `SalesReturn/docs/sales-return.md` mục cùng
tên cho bối cảnh đầy đủ — screenshot khoanh đỏ toolbar báo thiếu "Ghi sổ" dù "Bỏ ghi" đã có).

| File | Thay đổi |
|---|---|
| `ViewModels/SalesOrderListViewModel.cs` | Inject `IConfirmSalesOrderUseCase`; thêm `CanConfirmSelected => SelectedOrder is { Status: 1 or 2 }` (Held/Draft — cả 2 đều "Treo" sau khi gộp); thêm `ConfirmSalesOrderAsync` command (mirror `UnconfirmSalesOrderAsync`, dùng `MessageBox.Show` khi lỗi giống pattern sẵn có của module này) |
| `Views/SalesOrderListView.xaml` | Nút toolbar "📗 Ghi sổ" (trước "↩️ Bỏ ghi"); thêm vào context menu + `KeyBinding Ctrl+G` |

Verify: `dotnet build -p:EnableWindowsTargeting=true` 0 lỗi. **Chưa test thật trên UTM.**

**Xác nhận sau khi hỏi lại (cùng ngày)**: user hỏi "có check hợp lệ trước khi enable Ghi sổ không" —
ban đầu hiểu nhầm thành "kiểm tra đủ tồn kho thật trước khi bật nút" (SalesOrder Ghi sổ TRỪ kho nên
về lý thuyết có thể fail thật nếu hết tồn giữa lúc Treo và lúc bấm — khác SalesReturn luôn cộng kho
nên không bao giờ fail; đã investigate: cần 1 API mới + refactor `ConfirmSalesOrderUseCase` để tách
logic check dùng chung, hiện chưa tồn tại). Nhưng sau khi hỏi lại thì ý user chỉ là **enable/disable
theo đúng trạng thái vòng đời** (Treo → bật, Normal → tắt) — đúng như `CanConfirmSelected` đang làm
sẵn, **không cần sửa gì thêm**. Ghi lại rõ ở đây để không đề xuất lại tính năng "pre-check tồn kho"
này lần nữa trừ khi user chủ động yêu cầu lại.

## Update — 2026-09-11: gộp "Nháp" và "Treo" thành 1 trạng thái duy nhất "Treo"

Theo yêu cầu, mirror y hệt SalesReturn cùng ngày (xem `SalesReturn/docs/sales-return.md` mục cùng
tên cho bối cảnh đầy đủ). Chi tiết BE ở `be-window-lamour/.../Sales/docs/sales.md` mục cùng tên.
Tóm tắt phía WPF (`SalesOrderListItem.cs`, `SalesOrderListView.xaml`, `SalesOrderViewModel.cs`):

| Trước | Sau (2026-09-11, hôm nay) |
|---|---|
| `StatusLabel`: `1 → "⏸ Treo"`, `2 → "↩️ Bỏ ghi"`, `_ → "📄 Ghi sổ"` | `StatusLabel`: `0 → "📄 Ghi sổ"`, `_ → "⏸ Treo"` — Held(1) và Draft(2) giờ cùng 1 label |
| `SalesOrderListView.xaml` RowStyle có 2 `DataTrigger` (StatusLabel="⏸ Treo", StatusLabel="↩️ Bỏ ghi") | Gộp còn **1 `DataTrigger`** duy nhất (StatusLabel="⏸ Treo") — trigger "↩️ Bỏ ghi" bỏ hẳn vì không còn giá trị nào khớp |
| `SalesOrderViewModel.IsHeld => Status == 1` (popup) | `IsHeld => Status is 1 or 2` |

Không có bộ lọc "Trạng thái" riêng ở danh sách SalesOrder (khác SalesReturn) nên không có
`StatusOptions`/`FilterItem` nào cần sửa ở module này.

Verify: `dotnet build -p:EnableWindowsTargeting=true` 0 lỗi. **Chưa test thật trên UTM.**

## Update — 2026-09-11: "Cất" = "Ghi sổ" ngay (ĐẢO NGƯỢC quyết định 2026-09-10)

**Lần đổi ý thứ 3 cho khúc logic này** — mirror y hệt SalesReturn cùng ngày (xem
`SalesReturn/docs/sales-return.md` mục cùng tên cho bối cảnh đầy đủ: video quay MISA, tách frame xác
nhận hành vi trước khi sửa). Chi tiết thay đổi BE ở
`be-window-lamour/.../Sales/docs/sales.md` mục cùng tên. Tóm tắt phía WPF (`SalesOrderViewModel.cs`):

| Trước (2026-09-10) | Sau (2026-09-11, hôm nay) |
|---|---|
| Cờ `IsArmed` — bấm toggle lần 1 chỉ đổi nhãn + mở khóa Xóa, KHÔNG gọi BE; lần 2 mới thật sự Confirm | **Xóa hẳn `IsArmed`** — `ToggleConfirmAsync` bấm 1 lần gọi Confirm/Unconfirm thật ngay |
| `UnpostButtonLabel => (!IsConfirmed && IsArmed) ? "Ghi sổ" : "Bỏ ghi"` | `UnpostButtonLabel => IsConfirmed ? "Bỏ ghi" : "Ghi sổ"` |
| `CanDeleteOrder => ... && IsReadOnly && IsArmed` | `CanDeleteOrder => CurrentOrder is not null && !IsConfirmed && IsReadOnly` (bỏ `IsArmed`, giữ `IsReadOnly`) |
| `AddNewAsync`/`InitializeAsync`/`SaveAsync` set/reset `IsArmed` | Bỏ hẳn các dòng liên quan `IsArmed` |

Vì BE (`Create/UpdateSalesOrderUseCase`) giờ luôn trả về `Normal` ngay sau khi Cất (đã trừ tồn kho),
form khóa lại và nút toggle hiện sẵn "Bỏ ghi" dùng được ngay.

Không đổi XAML. Verify: `dotnet build -p:EnableWindowsTargeting=true` 0 lỗi. **Chưa test thật trên
UTM.**

## Update — 2026-09-11: mở rộng context menu chuột phải + thêm phím tắt thật trên danh sách

Theo yêu cầu (cùng screenshot menu chuột phải MISA đã dùng khi tạo menu này lần đầu — xem mirror ở
`SalesReturn/docs/sales-return.md` mục cùng ngày): mở rộng context menu sẵn có trên `OrdersGrid`,
thêm icon emoji, thêm mục "Bỏ ghi" (command đã có sẵn từ trước nhưng chưa lên menu), và lần đầu tiên
wiring **KeyBinding thật** cho các phím tắt (trước đây `InputGestureText` chỉ là chữ trang trí).

| File | Thay đổi |
|---|---|
| `Views/SalesOrderListView.xaml` (`DataGrid.ContextMenu`) | Thêm icon (➕📋👁🗑️↩️📨✉️💬) cho tất cả mục có sẵn; thêm mục mới ↩️ "Bỏ ghi" (Ctrl+B) → `UnconfirmSalesOrderCommand` |
| `Views/SalesOrderListView.xaml` (`UserControl.InputBindings`, mới) | `KeyBinding` thật cho Ctrl+N (Thêm) / Ctrl+E (Xem→`EditSalesOrderCommand`) / Ctrl+D (Xóa) / Ctrl+B (Bỏ ghi) |

**Quyết định quan trọng — Ctrl+C ("Nhân bản") KHÔNG được wiring KeyBinding thật**, dù các phím khác
đều có: WPF `DataGrid` mặc định dùng Ctrl+C để copy giá trị ô/dòng đang chọn vào clipboard (dán qua
Excel) — đây là hành vi kế toán chắc chắn đang dùng thường xuyên. Nếu gán Ctrl+C cho lệnh "Nhân bản"
sẽ đè mất tính năng copy-ô mặc định. Đã hỏi và xác nhận: **giữ Ctrl+C = copy ô** (menu vẫn hiển thị
chữ "Ctrl+C" cho giống ảnh mẫu, nhưng không có `KeyBinding` thật đứng sau nó).

Không đổi BE, không đổi ViewModel. Verify: `dotnet build -p:EnableWindowsTargeting=true` 0 lỗi
(cross-compile trên Mac). **Chưa test thật trên UTM.**

## Update — 2026-09-11: bỏ dialog xác nhận khi bấm "Bỏ ghi" trên danh sách

Theo yêu cầu — clone cùng thay đổi vừa làm cho SalesReturn sang SalesOrder (xem
`SalesReturn/docs/sales-return.md` mục "Update — 2026-09-11: bỏ dialog xác nhận..."): nút "Bỏ ghi"
trên toolbar danh sách bấm vào thẳng, không còn hỏi lại Yes/No.

| File | Thay đổi |
|---|---|
| `ViewModels/SalesOrderListViewModel.cs` (`UnconfirmSalesOrderAsync`) | Xóa khối `MessageBox.Show("Xác nhận bỏ ghi", ...)` + check `confirm != MessageBoxResult.Yes` — gọi thẳng `_unconfirmOrder.ExecuteAsync` |

**Chỉ áp dụng cho nút trên danh sách** — dialog xác nhận tương tự trong popup chi tiết
(`SalesOrderViewModel.ToggleConfirmAsync`, khi đang Confirmed bấm "Bỏ ghi") **KHÔNG đổi**, vẫn còn
cảnh báo Yes/No trước khi trừ lại tồn kho.

Không đổi BE. Verify: `dotnet build -p:EnableWindowsTargeting=true` 0 lỗi (cross-compile trên Mac).
**Chưa test thật trên UTM.**

## Update — 2026-09-10: tách "Cất" và "Ghi sổ", bỏ nút "Treo" độc lập

Theo yêu cầu (áp dụng đồng bộ cho cả SalesReturn — xem `SalesReturn/docs/sales-return.md` mục cùng
ngày): **"Cất" không còn tự Ghi sổ**. BE (`be-window-lamour`) đổi `CreateSalesOrderUseCase`/
`UpdateSalesOrderUseCase` luôn kết thúc ở `Status = Held` thay vì `Normal`, không đụng tồn kho;
thêm `POST /{id}/confirm` ("Ghi sổ" thật — trừ tồn kho) tách khỏi Create/Update. Xem
`be-window-lamour/.../Sales/docs/sales.md` mục "Update — 2026-09-10" cho chi tiết BE.

Phía WPF:

- **`DocumentToolbar`** — thêm DP `UnpostLabel` (mirror `SaveLabel` có sẵn), bind
  `Text="{Binding UnpostLabel, ElementName=Self}"` cho nút "Bỏ ghi" thay vì text tĩnh — cho phép đổi
  label động theo trạng thái (dùng chung control với Payment/Receipt/WarehouseReceipt, không đổi mặc định).
- **`SalesOrderViewModel`** — bỏ hẳn `HoldCommand`/`HoldAsync`/`CreateThenHoldAsync`/`CanUnlock`/
  `ShowHoldSection` (nút "Treo" độc lập, dư thừa với luồng mới — muốn về Treo từ Confirmed thì đi
  Bỏ ghi → Sửa → Cất). Thêm `IsHeld`, `IConfirmSalesOrderUseCase _confirmOrder`. `UnconfirmCommand`
  đổi tên/gộp thành `ToggleConfirmCommand` (`CanExecute = IsHeld || IsConfirmed`) — 1 nút duy nhất
  trên toolbar: Held → hiện "Ghi sổ" (gọi Confirm, cộng/trừ kho), Confirmed → hiện "Bỏ ghi" (gọi
  Unconfirm, logic hoàn tồn kho không đổi). `UnpostButtonLabel` computed property cấp label động.
- **`SalesOrderWindow.xaml`** — `UnpostCommand="{Binding ToggleConfirmCommand}"` +
  `UnpostLabel="{Binding UnpostButtonLabel}"`; bỏ binding `HoldCommand`.
- **`SalesOrderListViewModel`/`SalesOrderListView.xaml`** — bỏ nút "⏸ Treo" độc lập trên toolbar
  danh sách (`HoldSalesOrderCommand`/`HoldSalesOrderAsync`, cùng lý do dư thừa như trên popup).
- **Client-side use case chain** (`Data/Services/ISalesOrderService.cs` + impl,
  `Data/Repositories/ISalesOrderRepository.cs` + impl, `Domain/UseCases/`) — đổi `HoldAsync`
  (`PUT /{id}/hold`) → `ConfirmAsync` (`POST /{id}/confirm`) xuyên suốt 3 lớp; xóa
  `IHoldSalesOrderUseCase`/`HoldSalesOrderUseCase.cs`, thêm `IConfirmSalesOrderUseCase`/
  `ConfirmSalesOrderUseCase.cs`. DI trong `HomeServiceCollectionExtensions.cs` đổi tương ứng.
- **`SalesOrderListItem`** — không đổi (đã có sẵn case `1 => "⏸ Treo"` từ trước).

**Verify**: `dotnet build src/DesktopLamour/DesktopLamour.csproj -p:EnableWindowsTargeting=true` —
0 lỗi, 0 warning (build cross-compile được trên Mac dù target `net8.0-windows`, bắt lỗi C#/XAML dù
không chạy được runtime thật). Logic BE tương đương đã test thật qua curl+psql trên SalesReturn (xem
sales-return.md) — SalesOrder dùng chung pattern, đảo chiều trừ/cộng kho, **chưa test qua UTM thật**.

### State machine toggle sửa lại (cùng ngày) — mirror SalesReturn sau khi chốt qua mô phỏng tương tác

Test tay lộ ra toggle 2 chiều đơn giản ở trên (1 lần bấm = gọi thẳng Confirm/Unconfirm) không đúng
ý — đã sửa theo đúng state machine chốt cho `SalesReturnViewModel` qua 1 Artifact mô phỏng tương
tác, xem đầy đủ bảng + link ở `SalesReturn/docs/sales-return.md` mục "State machine đã chốt":

- Thêm cờ WPF-only `IsArmed` (không map từ `CurrentOrder.Status`). `ToggleConfirmAsync`: lần bấm
  đầu khi chưa Normal (`!IsConfirmed && !IsArmed`) chỉ set `IsArmed=true`, KHÔNG gọi BE; lần bấm sau
  mới gọi `_confirmOrder`/`_unconfirmOrder` thật. Bỏ ghi (Normal→Draft) hạ cánh với `IsArmed=true`
  sẵn (không bắt bấm "Bỏ ghi" lại từ đầu để Ghi sổ tiếp).
- `CanDeleteOrder` (mới, thay `DeleteCommand` dùng chung `IsEditable` như trước) =
  `!IsConfirmed && IsReadOnly && IsArmed`.
- `SaveAsync` giờ luôn `IsReadOnly=true; IsArmed=false;` sau Cất (đảo ngược "form không khóa sau
  Cất" lúc đầu phiên). `InitializeAsync` mở chứng từ có sẵn từ danh sách cũng luôn khóa
  (`IsReadOnly=true`), `IsArmed = (Status == 2)` (Draft).
- BE `ConfirmSalesOrderUseCase` guard nới từ `Status != Held` → chỉ chặn khi `Status == Normal`.

---

## Update — 2026-09-09: "Bỏ ghi" thật + Cất giữ popup mở (clone từ SalesReturn cùng ngày)

Theo yêu cầu "clone action đã làm bên Chứng từ hàng trả lại" — tái kích hoạt Draft/Confirmed thật
cho SalesOrder, đảo ngược 1 phần quyết định "2026-09-07" bên dưới (form không còn sửa được ngay sau
Ghi sổ nữa).

**Quan trọng — "Treo" và "Bỏ ghi" giờ CÙNG TỒN TẠI, có phần chồng chéo chức năng:**
`HoldAsync`/"⏸ Treo" đã có sẵn từ trước (comment 2026-09-01 tại `CanUnlock`) vốn ĐÃ được thiết kế
để "mở khóa nhanh 1 đơn Normal" (đảo tồn kho, chuyển Held) — nhưng KHÔNG khóa form lại (Held vẫn
`IsEditable = true` ngay). "↩️ Bỏ ghi" (Draft, mới) làm việc tương tự (đảo tồn kho) nhưng CÓ khóa
form, cần bấm thêm "Sửa". Cả 2 nút cùng có mặt trên toolbar — không gộp/xóa "Treo" (ngoài phạm vi
yêu cầu, "Treo" còn dùng để lưu tạm 1 đơn MỚI chưa hoàn chỉnh — vai trò "Bỏ ghi" không có).

- **BE — `SalesOrder.cs`**: thêm `SalesOrderStatus.Draft = 2` (song song `Normal=0`/`Held=1`).
  `IUnconfirmSalesOrderUseCase`/`UnconfirmSalesOrderUseCase.cs` (mới) — mirror `HoldSalesOrderUseCase`
  gần như nguyên vẹn (guard 2-pass hoàn tồn kho) nhưng guard `Status == Normal` (không phải
  `!= Held`) và target `Draft`. `UpdateSalesOrderUseCase`: `wasHeld` đổi thành
  `stockNotCurrentlyDeducted = Held || Draft` — tránh double-revert khi Update 1 đơn đang Draft.
  `DeleteSalesOrderUseCase` không đổi (đã sẵn `if (Status == Normal)`, Draft tự động an toàn).
  `POST /api/v1/sales-orders/{id}/unconfirm` (Controller + DI).
- **BE — validate Kho**: `CreateSalesOrderUseCase`/`UpdateSalesOrderUseCase` thêm `IWarehouseRepository`,
  validate `dto.WarehouseId` tồn tại (cho dòng không phải khuyến mại/đặt cọc) trước khi dùng — tránh
  lặp lại bug đã gặp ở SalesReturn (FK `warehouse_id` vi phạm → 500 chung chung thay vì 400 rõ ràng).
  `tests/SalesOrderAmountManualTests.cs` cập nhật mock `IWarehouseRepository` cho 6 test case hiện có.
- **WPF — `SalesOrderViewModel.cs`**: `IsEditable` đổi từ `!IsReadOnly` → `CurrentOrder is null ||
  (!IsConfirmed && !IsReadOnly)` — đơn Normal giờ LUÔN khóa, phải Bỏ ghi trước. `CanEdit`/`Edit()`
  đổi tương tự SalesReturn (`!IsConfirmed && IsReadOnly`, `Edit()` thêm 100 dòng trống). Thêm
  `UnconfirmCommand`/`UnconfirmAsync` (`CanExecute = IsConfirmed`, set `IsReadOnly = true` sau khi
  BE trả Draft — KHÔNG tự mở khóa). `SaveAsync` bỏ `RequestClose?.Invoke()`, thêm
  `CurrentOrder = result` — giữ popup mở sau Ghi sổ để bấm "In" ngay (mirror SalesReturn).
  `StatusLabel` switch thêm case `2 => "↩️ Bỏ ghi"`.
- **WPF — `SalesOrderWindow.xaml`**: `UnpostCommand` đổi từ `CancelCommand` (trước đó "Bỏ ghi" bị
  gán NHẦM vào lệnh Hủy/discard-changes, chưa từng là Unconfirm thật) → `UnconfirmCommand`.
  `SalesOrderWindow.xaml.cs` thêm cờ `_hasSaved` (set qua event `OrderSaved`) để `DialogResult = true`
  khi đóng popup sau khi đã Ghi sổ/Bỏ ghi mà không qua `RequestClose` — nếu không danh sách sẽ
  không reload (mirror bug đã fix ở SalesReturn cùng ngày).
- **WPF — danh sách**: `SalesOrderListItem.StatusLabel` + popup's `StatusLabel` switch đều thêm
  case Draft. Thêm nút "↩️ Bỏ ghi" vào toolbar `SalesOrderListView.xaml` (giữa "Treo" và "Xóa") +
  `UnconfirmSalesOrderCommand`/`CanUnconfirmSelected` (`SelectedOrder is { Status: 0 }`) trong
  `SalesOrderListViewModel.cs`. `DataGrid.RowStyle` thêm `DataTrigger` cho `"↩️ Bỏ ghi"` (cùng kiểu
  tô với "⏸ Treo").
- **Bug tự phát hiện + fix trong lúc code (chưa kịp chạy thật đã thấy qua rà logic)**: công thức
  `IsEditable`/`CanEdit` mới (`!IsConfirmed && ...`) vô tình xóa mất lối thoát cũ của chế độ xem
  chỉ-đọc (mở từ "Sổ chi tiết bán hàng", `Initialize(..., isReadOnly: true)`) — trước đây bấm "Sửa"
  ở đó mở khóa được NGAY bất kể đơn Normal hay không (`CanEdit` cũ chỉ là `IsReadOnly`). Vì view-mode
  và trạng thái "vừa Bỏ ghi" đều có `IsReadOnly=true`, không có cách phân biệt 2 case chỉ bằng
  `IsConfirmed`. Fix: thêm cờ mới `IsViewOnlyMode` (set 1 lần bởi `SalesOrderWindow.Initialize`,
  KHÔNG đổi sau đó — khác `IsReadOnly` vốn mutable qua `Edit()`/`UnconfirmAsync`) để phân biệt rõ 2
  trường hợp: `CanEdit => CurrentOrder is not null && IsReadOnly && (IsViewOnlyMode || !IsConfirmed)`,
  `IsEditable => CurrentOrder is null || (!IsReadOnly && (IsViewOnlyMode || !IsConfirmed))` — giữ
  nguyên hành vi cũ cho chế độ xem, chỉ áp rule mới cho luồng mở bình thường.
- Build + `dotnet test` (6/6 pass) 0 lỗi. **Chưa test thật trên UTM.**

> **Jira:** — | **Branch:** `dev` | **Last updated:** 2026-09-09 (bỏ hẳn validate "Số tiền trừ cọc vượt quá tổng số dư cọc còn lại" ở client trong `SalesOrderViewModel.SaveAsync` — theo yêu cầu, chặn sớm này redundant với validate thật ở BE `CreateDepositDeductionUseCase` (tự phân bổ FIFO qua nhiều Deposit, cùng message, trả 400 nếu vượt) nên bỏ không mất ràng buộc; biến `depositLine` vẫn giữ, chỉ bỏ khối `if (deductAmount > depositLine.AvailableDepositBalance)`) | 2026-09-08 (tách "Ghi sổ" khỏi in — `SalesOrderViewModel.SaveAsync` bỏ `ShowPrintPreview(result, …)` sau khi lưu; Ghi sổ giờ chỉ lưu đơn (+ trừ cọc nếu có) rồi đóng form về danh sách. Muốn in bấm nút "In" trên toolbar (`PrintCommand` — in được cả khi chưa Ghi sổ). Workflow "từng bước" giống MISA, đồng bộ với `SalesReturnViewModel` cùng ngày) | 2026-09-07 (bỏ khóa form popup `SalesOrderWindow` sau khi Ghi sổ — `IsEditable => !IsReadOnly`, đơn Normal sửa/xóa/Cất trực tiếp không cần bấm "Treo" trước; BE vốn đã không guard trạng thái. Chỉ còn khóa ở chế độ xem chỉ-đọc từ "Sổ chi tiết bán hàng") | **Generated:** 2026-05-01 | 2026-08-31 (đổi mặc định lọc ngày trên "Chứng từ bán hàng" từ Hôm nay → Đầu tháng đến hiện tại, đồng bộ toàn app — xem changelog cuối file) | 2026-08-26 (khôi phục tile "📊 Báo cáo" trên `SalesView`, mở lại `SalesOrderReportView` — chạy song song với panel nhúng, không thay thế) | 2026-08-22 (panel "Báo cáo bán hàng theo Mặt hàng" trên `SalesView` giờ có đầy đủ field lọc — Kỳ báo cáo/Từ-Đến ngày/ĐVT/Nhóm VTHH/Nhân viên/Khách hàng/Mặt hàng — chuyển nguyên từ popup `SalesOrderReportFilterWindow` cũ; xoá tile "📊 Báo cáo", panel này giờ là cách duy nhất xem báo cáo bán hàng) | 2026-08-22 (thêm panel "Báo cáo theo Mặt hàng" nhúng thẳng trên `SalesView` — màn hình hub "Bán hàng" vào từ Trang chủ, KHÔNG phải `SalesOrderListView`/"Chứng từ bán hàng" như thử ban đầu — thu gọn được, tự load đầu tháng đến hiện tại khi mở màn hình) | 2026-08-22 (nút "📊 Báo cáo" — chuyển ra toolbar `SalesOrderListView` rồi chuyển NGAY LẠI tile menu `SalesView` cùng ngày theo yêu cầu sửa lại — vị trí cuối cùng: tile trên `SalesView`, y hệt trước khi có thay đổi này) | 2026-08-22 (Sổ chi tiết bán hàng — thêm filter textbox riêng theo từng cột trên `SalesOrderReportDetailView`) | 2026-08-15 (Đặt cọc qua dòng sản phẩm trên chính XK — dropdown Trừ cọc giờ hiện số XK gốc thay vì số DC — xem `Features/Deposits/docs/deposits.md` BE cho chi tiết đầy đủ) | 2026-08-15 (đổi prefix Chứng từ bán hàng BC → XK toàn project, kể cả 14 đơn cũ đã ghi sổ) | 2026-08-09 (Trừ cọc tích hợp vào dropdown chọn sản phẩm)

---

## PRD Summary

> Module quản lý đơn hàng bán trong WPF Desktop Lamour — tạo/sửa/xóa đơn bán hàng kèm dòng chi tiết sản phẩm, hỗ trợ treo đơn.

- **Goal:** Cho phép nhân viên Lamour tạo, theo dõi, và treo đơn hàng bán; tự động trừ tồn kho từ BE khi ghi sổ.
- **User story:** As a Lamour staff, I want to create sales orders with product line items so that customer transactions are recorded and inventory is automatically updated.
- **Acceptance criteria:**
  - [x] Form nhập đơn hàng với đầy đủ thông tin header (khách hàng, nhân viên bán, ngày, điều khoản TT...)
  - [x] Danh sách dòng hàng (DataGrid) với cột "Tỷ lệ CK(%)" và tính toán tự động `Amount = Quantity × UnitPrice × (1 − CK/100)`
  - [x] Footer 3 giá trị thẳng hàng: Tổng tiền hàng (gross) / Tổng tiền chiết khấu / Tổng tiền thanh toán (net)
  - [x] Tự động sinh số chứng từ `XK{5 digits}` từ BE endpoint `GET /api/v1/sales-orders/next-code`
  - [x] Điều hướng Prev/Next giữa các đơn hàng
  - [x] Tạo mới / Cập nhật / Xóa đơn hàng qua BE API
  - [x] Popup alert khi ghi sổ thất bại — hiện tất cả sản phẩm không đủ kho cùng lúc
  - [x] Confirm dialog trước khi chỉnh sửa đơn hàng
  - [x] Cột "Trạng thái" trong danh sách đơn hàng (`📄 Ghi sổ` / `⏸ Treo`)
  - [x] Nút "⏸ Treo" trong toolbar danh sách
  - [x] ~~Đơn đã Confirmed không thể sửa, xóa, hoặc treo~~ — bỏ status "Confirmed" (2026-07-16), chỉ còn Ghi sổ (0) / Treo (1)
  - [x] In hóa đơn bán hàng (preview + print) tự động mở sau khi "Ghi sổ" thành công (2026-07-15)
  - [x] Tính thuế theo `Product.VatRate` khi ghi sổ — cột "Thuế suất"/"Tiền thuế" trên DataGrid + "Tổng tiền thuế"/"Tổng thanh toán (gồm thuế)" ở footer (2026-07-15)
  - [x] Tile "📊 Báo cáo" trên màn hình menu "Bán hàng" (`SalesView`, cùng cấp "Chứng từ bán hàng"/"Hàng bán bị trả lại"/"Phiếu cọc"/"Báo cáo trừ cọc"; 2026-08-22: đã thử chuyển xuống toolbar `SalesOrderListView` rồi chuyển ngay lại đây trong ngày theo yêu cầu — vị trí cuối cùng vẫn là tile trên `SalesView` như từ 2026-07-18) → popup filter (Mặt hàng/Nhân viên/Khách hàng/Đơn vị tính/Nhóm VTHH/Kỳ báo cáo/Từ-Đến ngày) → trang báo cáo riêng với DataGrid + xuất Excel + in (2026-07-16, mở rộng 2026-07-18)
  - [x] Double-click 1 dòng trong báo cáo tổng hợp → drill down sang trang "Sổ chi tiết bán hàng" liệt kê đúng các chứng từ khớp dòng đó (2026-07-31)
  - [x] "Sổ chi tiết bán hàng" — mỗi cột DataGrid có 1 filter riêng nhúng thẳng trong header (không phải popup, luôn hiện sẵn): 6 cột text (Số chứng từ/Khách hàng/Nhân viên/Mã hàng/Tên hàng/ĐVT) có 1 ô nhập lọc contains; cột Ngày hạch toán + 7 cột số (Số lượng/Đơn giá/CK%/Thành tiền/Thuế suất/Tiền thuế/Tổng cộng) có 1 `ComboBox` toán tử (=, ≠, <, ≤, >, ≥) đặt cạnh 1 ô nhập giá trị/DatePicker, cả 2 nằm ngay trong header, không cần bấm mở gì; ảnh hưởng tới cả tổng cộng footer và Print/Xuất Excel/Email/Zalo; nút "🧹 Xóa điều kiện" reset toàn bộ 14 filter cùng lúc (2026-08-22)
  - [x] `SalesView` (màn hình hub "Bán hàng", vào từ Trang chủ → 🛒 Bán hàng, 5 tile: Chứng từ bán hàng/Hàng bán bị trả lại/**Báo cáo**/Phiếu cọc/Báo cáo trừ cọc) — tile "📊 Báo cáo" (khôi phục 2026-08-26, sau khi từng bị xoá 2026-08-22) mở `SalesOrderReportFilterWindow` → `SalesOrderReportView`, trang riêng, đổi được "Thống kê theo" (7 kiểu) + group/subtotal + In/Xuất Excel/Email/Zalo/"Chọn tham số" đổi lại filter tại chỗ — xem mục "Báo cáo bán hàng" bên dưới. Panel "📊 Báo cáo bán hàng theo Mặt hàng" từng nhúng thẳng trên `SalesView` (2026-08-22–2026-08-26, cộng dồn cố định theo Mặt hàng) **đã bị gỡ bỏ hoàn toàn** — trùng chức năng với tile sau khi tile được khôi phục.
  - [x] "Trừ cọc" — mỗi cọc còn số dư của khách hàng đang chọn hiện như 1 lựa chọn trong dropdown Mã hàng/Tên hàng (như 1 "sản phẩm ảo"); chọn → dòng tự chuyển Mã hàng=số chứng từ cọc, Tên hàng="Trừ cọc", các cột không liên quan bị disable; gõ số tiền vào "Thành tiền" (số dương, tự lưu âm) → trừ thẳng vào "Tổng thanh toán (gồm thuế)"; Ghi sổ xong tự gọi BE tạo `DepositDeduction` (2026-08-09)

---

## Business Rules

| Rule | Description |
|------|-------------|
| Số chứng từ | Lấy từ BE qua `GET /api/v1/sales-orders/next-code` khi mở form — trả `XK{5 digits}` (`XK00001`...); không còn tự tính từ full-list cache |
| Khách hàng bắt buộc | `SelectedCustomer` phải được chọn trước khi save |
| Tìm khách hàng theo SĐT | Ô "Khách hàng" (`AppSearchableComboBox`) match theo `Code`, `Name`, **và `Phone`** (2026-07-15) — gõ số điện thoại cũng lọc ra khách hàng tương ứng |
| Hiển thị SĐT trong dropdown (2026-07-15) | Dropdown list hiện `"Mã — Tên — SĐT"` (qua `ISearchableItem.DropdownText` + `SearchableItemDropdownTextConverter`); ô input sau khi chọn vẫn gọn `"Mã — Tên"` (`DisplayText`) như cũ |
| Ít nhất 1 dòng | `Lines.Count > 0` — validate tại ViewModel trước khi gọi API |
| Auto-calc Amount | `Amount = Quantity × UnitPrice × (1 − DiscountRate/100)` — khi `Quantity`, `UnitPrice`, hoặc `DiscountRate` thay đổi |
| Tỷ lệ CK | `DiscountRate` (0–100) per line; clamp tại BE; WPF nhập trực tiếp vào DataGrid |
| Tính thuế theo sản phẩm (2026-07-15) | Khi chọn sản phẩm cho 1 dòng → `TaxRate` tự set từ `Product.VatRate` (qua `SalesOrderTaxCalculator.ToPercent`: `Five→5`, `Eight→8`, `Ten→10`, còn lại → `0`); `TaxAmount = Amount × TaxRate/100`, đọc-only trên DataGrid (không nhập tay) — BE luôn tính lại authoritative, WPF chỉ là preview |
| Hàng khuyến mại → giá/CK/thuế = 0 (2026-07-25) | Tick "Hàng KM" (`IsPromotion=true`) → `UnitPrice`/`DiscountRate`/`TaxRate` tự set về `0` ngay (→ `Amount`/`TaxAmount` = 0 theo công thức có sẵn); ô "Đơn giá"/"Tỷ lệ CK(%)" chuyển `IsEnabled=False` (nền xám) khi dòng là KM — không cho sửa tay. Bỏ tick lại → khôi phục `UnitPrice`/`TaxRate` từ `SelectedProduct` (giống lúc mới chọn sản phẩm). **BE ghi đè lại y hệt (authoritative)** khi Ghi sổ — `CreateSalesOrderUseCase`/`UpdateSalesOrderUseCase` ép `UnitPrice=0`/`DiscountRate=0`/`TaxRate=0` nếu `dto.IsPromotion=true`, bất kể client gửi gì lên |
| Footer totals | `TotalAmount` = Σ(Qty×UnitPrice) gross; `TotalDiscount` = Σ(Qty×UnitPrice×CK/100); `TotalPayment` = TotalAmount − TotalDiscount (**chưa gồm thuế**); `TotalTaxAmount` = Σ(line.TaxAmount); `GrandTotal` = TotalPayment + TotalTaxAmount (tổng thanh toán thật, gồm thuế) |
| TK mặc định | `ReceivableAccount = "131"`, `RevenueAccount = "511"` điền sẵn khi thêm dòng |
| Auto-fill Description | Khi chọn khách hàng → `Description = "Bán hàng {TênKH}"` |
| Auto-select NV bán hàng | Khi chọn khách hàng → tự động chọn NV có `Id == Customer.SaleCareEmployeeId`; bỏ qua (để trống) nếu khách hàng chưa gán NV chăm sóc |
| Dirty tracking + confirm đóng | `IsDirty` bật sau `InitializeAsync`; click "Đóng" hoặc X khi `IsDirty = true` → hiện dialog xác nhận |
| PaymentDueDate tự tính | Khi nhập `PaymentDueDays` → `PaymentDueDate = DocumentDate + days` |
| UTC → Local | Dates từ API (`AccountingDate`, `DocumentDate`, `PaymentDueDate`) được convert sang local time khi hiển thị |
| HttpClient base URL | `http://192.168.64.1:5282` (MacBook từ UTM VM) |
| Token | `IAuthTokenStorage.GetToken()` inject vào Authorization header |
| BE error body | `EnsureSuccessOrThrowAsync` đọc `{ "error": "..." }` từ body 400 response → throw `Exception(message)` với text thực của BE |
| Alert khi ghi sổ lỗi | `SaveAsync` catch block gọi `MessageBox.Show(ex.Message, "Không thể ghi sổ", ..., Warning)` — hiện tất cả sản phẩm không đủ kho cùng lúc |
| Confirm trước khi sửa | `EditSalesOrderAsync` hiện `MessageBox.Show(YesNo)` trước khi mở form chỉnh sửa |
| SalesOrderStatus (2026-07-16) | `0` = Normal, nhãn hiển thị **"📄 Ghi sổ"** (mặc định khi tạo mới, BE quyết định), `1` = Held (⏸ Treo). Status `2` (Confirmed/"✅ Xác nhận") và endpoint `PUT /{id}/confirm` **đã bị xoá hoàn toàn** khỏi BE lẫn WPF |
| Treo đơn | `HoldSalesOrderCommand` → PUT `/{id}/hold` — không còn action nào khác thay đổi status |
| Báo cáo là filter-popup + trang riêng (2026-07-16) | Tile "📊 Báo cáo" trên `SalesView` (2026-07-18: chuyển từ toolbar `SalesOrderListView` lên đây; 2026-08-22: thử chuyển xuống lại toolbar rồi đảo ngược ngay trong ngày — vị trí cuối cùng vẫn ở `SalesView`) mở `SalesOrderReportFilterWindow` (chỉ chứa filter, `ShowDialog`) — không phải trang báo cáo hiển thị luôn; submit xong mới điều hướng sang `SalesOrderReportView` (trang riêng, không phải popup) |
| Báo cáo filter optional (mở rộng 2026-07-18) | Mặt hàng (checklist multi-select), Nhân viên/Khách hàng (single-select), Đơn vị tính/Nhóm VTHH (single-select, "Tất cả" = không lọc), Kỳ báo cáo (preset) + Từ ngày/Đến ngày đều optional — không chọn gì thì báo cáo trả về toàn bộ dòng |
| Báo cáo đổi sang bảng TỔNG HỢP (2026-07-18) | `SalesOrderReportView` không còn hiển thị theo dòng chứng từ chi tiết — mỗi hàng hiển thị giờ là 1 nhóm đã CỘNG DỒN cả kỳ lọc (per `(product, customer, employee)` hoặc tập con tuỳ "Thống kê theo"), khớp thiết kế tham chiếu kiểu MISA "TỔNG HỢP BÁN HÀNG THEO..." — không còn cột Số chứng từ/Ngày |
| Báo cáo gộp cả Hàng bán bị trả lại (2026-07-18) | Gọi endpoint mới `GET /summary-report` — BE tự merge dữ liệu Sales + SalesReturn; cột "SL trả lại"/"Giá trị trả lại" là số liệu THẬT (không phải 0 placeholder) |
| Báo cáo bỏ qua sản phẩm/KH/NV không hoạt động (2026-07-18) | Chỉ hiện các nhóm có ít nhất 1 dòng bán hoặc trả lại trong kỳ — khác ảnh tham chiếu MISA (liệt kê mọi sản phẩm kể cả SL=0); quyết định có chủ đích để giới hạn phạm vi |
| "Giá trị giảm giá" luôn = 0 (2026-07-18) | Cột hiển thị theo đúng layout ảnh tham chiếu nhưng khái niệm "giảm giá" (price-reduction, khác chiết khấu) không được model ở BE — cột này chỉ để khớp bố cục, chưa có dữ liệu thật |
| Mặt hàng là multi-select (2026-07-18) | `SalesOrderReportFilterWindow` đổi ô "Mặt hàng" từ `AppSearchableComboBox` single-select sang `DataGrid` checklist (`ProductCheckItem.IsSelected`); "Chọn tất cả" toggle chọn/bỏ chọn toàn bộ danh sách đang hiển thị |
| Đơn vị tính / Nhóm VTHH lọc client-side (2026-07-18) | `Product.Unit`/`Product.Category` là string tự do, KHÔNG có bảng lookup riêng — dropdown lấy distinct values từ danh sách Products đã load sẵn (`IGetProductsUseCase`), không cần API mới. Chọn ĐVT/Nhóm VTHH sẽ lọc lại checklist Mặt hàng hiển thị (client-side), đồng thời gửi `unit`/`category` lên BE để lọc kết quả báo cáo |
| Kỳ báo cáo (2026-07-18) | Dropdown preset (`SalesOrderReportPeriods`: Hôm nay/Hôm qua/Tuần này/Tuần trước/Tháng này/Tháng trước/Đầu tháng đến hiện tại/Quý này/Năm nay/Tùy chỉnh) tự động điền `FromDate`/`ToDate`; mặc định "Đầu tháng đến hiện tại" khi mở popup; chọn "Tùy chỉnh" hoặc tự sửa tay 2 DatePicker không bị ghi đè |
| Thống kê theo — 7 kiểu (2026-07-18) | Dropdown `SalesOrderReportTypes`: Mặt hàng / Mặt hàng & khách hàng / Mặt hàng & nhân viên / Khách hàng / Nhân viên / Khách hàng & nhân viên / Khách hàng & mặt hàng. Chỉ đổi CÁCH HIỂN THỊ (group + subtotal) trên `SalesOrderReportView` — không đổi filter nào, không gọi API khác, dữ liệu vẫn là cùng 1 danh sách dòng phẳng từ BE |
| Nesting 2 chiều (2026-07-18) | Với type 2 vế (vd "Mặt hàng & khách hàng"), thứ tự nhóm theo đúng thứ tự nhãn — group ngoài = vế đầu, subgroup trong = vế sau, dòng "Cộng" đóng mỗi cấp; "Mặt hàng & khách hàng" và "Khách hàng & mặt hàng" cho cùng 1 tập dữ liệu nhưng lồng nhau theo chiều ngược lại |
| Filter độc lập với Thống kê theo (2026-07-18) | Đổi type KHÔNG ẩn/disable filter nào — Mặt hàng checklist, Nhân viên, Khách hàng, Đơn vị tính, Nhóm VTHH, Kỳ báo cáo luôn hiển thị và dùng được bất kể type nào đang chọn |
| Print/Excel giữ nguyên phẳng (2026-07-18) | `PrintCommand`/`ExportExcelCommand` vẫn xuất `Lines` (danh sách phẳng, không group/subtotal) — chỉ `DisplayRows` trên DataGrid màn hình có group/subtotal; quyết định có chủ đích để giới hạn phạm vi, có thể mở rộng sau nếu cần |
| Drill-down toàn bộ 7 kiểu thống kê (2026-07-31) | Double-click áp dụng cho mọi report type, không riêng "Khách hàng" — vì `ReportDisplayRow` luôn biết ID của dimension nó đại diện bất kể Product/Customer/Employee |
| Drill-down trigger = double-click dòng (2026-07-31) | Double-click 1 dòng SẢN PHẨM/KHÁCH HÀNG/NHÂN VIÊN con (leaf row) trong `ReportGrid` → mở trang "Sổ chi tiết bán hàng"; double-click trúng dòng GROUP HEADER (Expander của report 2 chiều) không làm gì nếu chưa từng chọn dòng nào trước đó — `DataGrid.SelectedItem` không đổi khi click vào Expander (nó không phải 1 data row thật) |
| Drill-down lọc theo CẢ 2 chiều khi report 2 vế (2026-07-31) | Vd "Khách hàng & mặt hàng": double-click dòng sản phẩm trong nhóm 1 khách hàng → sổ chi tiết lọc theo ĐÚNG `customer_id` VÀ `product_id` đó (không chỉ 1 chiều) — `ReportDisplayRow` lưu ID của cả outer dimension (`SetOuterId`, gắn cùng lúc với `GroupKey`/`GroupLabel`) lẫn inner dimension (`Aggregate` tự set qua `IdFor`) |
| Drill-down kế thừa filter gốc (2026-07-31) | Ngày (Từ/Đến), Đơn vị tính, Nhóm VTHH từ `CurrentFilter` của báo cáo tổng hợp được truyền nguyên sang `SalesOrderDetailFilter` — chỉ thêm/ghi đè `product_id`/`customer_id`/`employee_id` theo dòng vừa click |
| ~~Sổ chi tiết chỉ có dữ liệu BÁN HÀNG, chưa gộp trả lại~~ (2026-07-31) — **ĐÃ XỬ LÝ 2026-12-02**, xem "Update — 2026-12-02" cuối file | Gọi lại `IGetSalesOrderReportUseCase`/`GET /report` (endpoint cấp DÒNG, trước đó không còn ai gọi từ 2026-07-18) — endpoint này chỉ trả `SalesOrderLine`, không có `SalesReturnLine`. Vì vậy tổng số liệu ở "Sổ chi tiết" sẽ KHÔNG khớp tuyệt đối với số "Doanh thu thuần" ở báo cáo tổng hợp (vốn đã gộp cả trả lại qua `/summary-report`) nếu khách/sản phẩm đó có phát sinh trả lại trong kỳ — phạm vi đã chốt với user, có thể mở rộng sau bằng cách merge thêm `ISalesReturnRepository.GetReportLinesAsync` |
| Sổ chi tiết bán hàng — lọc theo từng cột, nhúng thẳng trong header (mới 2026-08-22, sửa lại từ bản popup ban đầu) | `SalesOrderReportDetailView` mỗi cột có 1 control filter đặt ngay trong `DataGridTextColumn.HeaderTemplate`, KHÔNG dùng `Popup` — luôn hiện sẵn, không cần bấm mở. 6 cột text (Số chứng từ/Khách hàng/Nhân viên/Mã hàng/Tên hàng/ĐVT) chỉ có 1 `AppTextField` bind 2-way lên property `Filter*` (string) trên ViewModel, lọc = Contains (case-insensitive) trên đúng chuỗi hiển thị ở cell. Cột Ngày hạch toán + 7 cột số dùng `DateColumnFilter`/`NumericColumnFilter` (`Domain/Models/ColumnFilterModels.cs`) — 1 `ComboBox` nhỏ (chỉ hiện ký hiệu qua `FilterOperatorSymbolConverter`, tooltip hiện nhãn đầy đủ qua `FilterOperatorLabelConverter`) đặt cạnh 1 `AppTextField`/`DatePicker` nhập giá trị, cả 2 nằm trong 1 `Grid` 2 cột ngay dưới label tiêu đề — không có control nào ẩn sau click |
| Sổ chi tiết bán hàng — vì sao không dùng `Popup` | Bản đầu tiên dùng `ToggleButton` mở `Popup` chứa checklist/operator để tiết kiệm không gian (giống ảnh MISA tĩnh), nhưng user muốn nội dung lọc luôn hiện "kế bên icon" — không cần bấm. Đổi lại: bỏ hẳn checklist đa-giá-trị cho cột text (không đủ chỗ hiện inline), quay về Contains-textbox đơn giản; cột ngày/số giữ được operator+value vì `ComboBox` + `AppTextField`/`DatePicker` đủ nhỏ để nhúng cạnh nhau trong 1 header ~90-140px (đã nới rộng vài cột: Ngày hạch toán 105→135, Số lượng 75→95, Đơn giá 100→120, CK% 90→110, Thành tiền 110→130, Thuế suất 80→100, Tiền thuế 100→120, Tổng cộng 120→140, ĐVT 60→70) |
| Sổ chi tiết bán hàng — filter là client-side, không gọi lại API | `LoadAsync` load 1 lần vào `_allItems` (list gốc, không đổi khi lọc); `ApplyFilters()` derive `Items` (collection bind DataGrid) = `_allItems.Where(MatchesAllFilters)` mỗi khi 1 trong 14 filter đổi (6 property string qua `OnFilter*Changed` partial hook, 8 filter object qua callback `Changed` gán trong `WireColumnFilters()`) — không có round-trip BE nào cho việc lọc theo cột |
| Sổ chi tiết bán hàng — filter ảnh hưởng tổng + export | Vì `Print`/`ExportExcelCommand`/`SendEmailCommand`/`SendZaloCommand` (`BuildWorkbook`/`BuildReportDocument`) và tổng footer (`TotalQuantity`/`TotalAmount`/`TotalTaxAmount`/`TotalGrandTotal`) đều đọc từ `Items` (không phải `_allItems`), nên tất cả tự động chỉ tính/xuất trên các dòng đang khớp filter — không cần sửa gì thêm ở các command đó |
| Sổ chi tiết bán hàng — nút "Xóa điều kiện" | `ClearFiltersCommand` set 6 property `Filter*` (text) về rỗng, reset `Operator`/`Value`/`ValueText` về mặc định (`Equal`/`null` cho ngày, `LessOrEqual`/rỗng cho số) cho 8 filter ngày/số — mỗi thay đổi tự trigger `ApplyFilters()` riêng (gọi lại nhiều lần nhưng vô hại, dataset nhỏ) |
| Trừ cọc — "sản phẩm ảo" trong dropdown (2026-08-09) | Khi chọn khách hàng → load `AvailableDeposits` (chỉ cọc `RemainingBalance > 0`) → mỗi cọc bọc thành 1 `DepositProductPickerItem : ISearchableItem` (`Id` âm để không đụng `Product.Id` thật, `DisplayText = "DC00001 — Trừ cọc (còn 2,000,000)"`), trộn **ở đầu** `Products` (trước sản phẩm thật) — cả khi gõ tìm kiếm theo mã/tên. Chọn item này ở cột Mã hàng/Tên hàng (double-click như chọn sản phẩm bình thường) → `SalesOrderLineItem.SelectedProduct` setter set `IsDepositDeductionRow=true`, `LinkedDeposit`, `ProductId=0`, zero hoá `Quantity`/`UnitPrice`/`DiscountRate`/`TaxRate`/`ReceivableAccount`/`RevenueAccount`; chọn lại 1 sản phẩm thật cho cùng dòng đó thì khôi phục về trạng thái sản phẩm bình thường |
| Đặt cọc — tạo qua dòng sản phẩm trên chính XK (mới 2026-08-15) | Tồn tại 1 sản phẩm thật (`Product.IsDepositProduct = true`, đặt tên "Đặt cọc" — bật cờ qua tab "Ngầm định" ở popup Sửa sản phẩm) — thêm dòng này vào Sales Order như 1 sản phẩm bình thường (gõ tay "Thành tiền" = số tiền cọc), Ghi sổ xong BE tự tạo 1 `Deposit` gắn với chính đơn XK đó (`SourceSalesOrderId`). Không cần thao tác gì thêm phía WPF ngoài check cờ sản phẩm — dòng "Đặt cọc" tự bị BE loại khỏi validate/trừ tồn kho. Xem BE `Features/Deposits/docs/deposits.md` (changelog 2026-08-15) |
| Trừ cọc — dropdown hiện số XK gốc, không phải số DC (đổi 2026-08-15) | `DepositProductPickerItem.DisplayText`/`Code` ưu tiên `Deposit.SourceSalesOrderDocumentNumber` (số XK của đơn đã tạo ra cọc) thay vì `Deposit.DocumentNumber` (DC nội bộ); fallback về DC nếu cọc tạo thủ công qua màn Đặt Cọc riêng (không có `SourceSalesOrder`) |
| Trừ cọc — Mã hàng/Tên hàng tĩnh như sản phẩm thật | `LinkedDeposit` setter set `ProductCode = deposit.DocumentNumber`, `ProductName = "Trừ cọc"` — hiển thị y hệt 1 dòng sản phẩm (không phải combo nổi trong cell); double-click lại để đổi cọc vẫn ra đúng dropdown sản phẩm (đã lẫn sẵn các lựa chọn cọc) |
| Trừ cọc — Thành tiền luôn âm | `SalesOrderLineItem.Amount` setter: nếu `IsDepositDeductionRow=true` thì luôn lưu `-Math.Abs(value)` bất kể user gõ dấu gì — không áp dụng logic "thành tiền thủ công"/back-calculate Đơn giá của dòng sản phẩm (vô nghĩa vì `Quantity=0`) |
| Trừ cọc — không tính vào Tổng tiền hàng/Tổng tiền thanh toán, chỉ trừ vào Tổng thanh toán (gồm thuế) | `RecalculateTotals()`: `TotalAmount`/`TotalDiscount`/`TotalPayment`/`TotalTaxAmount` chỉ Sum trên `Lines.Where(!IsDepositDeductionRow)` (khớp cách BE tính `SalesOrder.TotalAmount`/`GrandTotal` — BE hoàn toàn không biết về Trừ cọc); riêng `GrandTotal = TotalPayment + TotalTaxAmount + Σ(dòng Trừ cọc.Amount)` (đã âm sẵn) — quyết định có chủ đích theo yêu cầu user, chấp nhận 2 số khác nhau tuỳ ô nhìn |
| Trừ cọc — không gửi lên BE như 1 dòng hàng | `BuildCreateRequest`/`BuildUpdateRequest`/`BuildPreviewOrderDto`: `Lines.Where(l => !l.IsDepositDeductionRow).Select(ToLineDto)` — dòng Trừ cọc không tồn tại trong `SalesOrderLineDto[]` gửi BE, không in ra hoá đơn |
| Trừ cọc — validate + gọi API sau khi Ghi sổ | `SaveAsync`: tìm `depositLine = Lines.FirstOrDefault(l => IsDepositDeductionRow && LinkedDeposit != null && Amount != 0)` — bỏ qua nếu dòng tồn tại nhưng chưa chọn cọc/chưa nhập tiền (không lỗi); nếu có, validate `|Amount| <= LinkedDeposit.RemainingBalance` trước khi gọi `_createOrder`/`_updateOrder`; sau khi đơn lưu thành công mới gọi `ICreateDepositDeductionUseCase.ExecuteAsync` với `SalesOrderId = result.Id` — nếu bước này lỗi thì đơn hàng VẪN đã lưu, chỉ hiện `MessageBox` cảnh báo riêng, không rollback |
| Trừ cọc — không tạo dòng Quỹ Tiền Mặt | Kế thừa nguyên thiết kế BE `DepositDeduction` (xem `Features/Deposits/docs/deposits.md` phía BE) — chỉ điều chỉnh `RemainingBalance` nội bộ, không đụng `CashTransaction` |

---

## Architecture Overview

### Key Components

| Layer | File | Role |
|-------|------|------|
| View (list) | `Views/SalesOrderListView.xaml` | Danh sách đơn + toolbar (Thêm / Sửa / Treo / Xóa / 📊 Báo cáo) + cột Trạng thái |
| ViewModel (list) | `ViewModels/SalesOrderListViewModel.cs` | Commands: Add/Edit/Hold/Delete; filter; ApplyFilter (không còn `OpenReport` — chuyển sang `SalesViewModel` 2026-07-18) |
| View (menu) | `Views/SalesView.xaml` | Menu "Bán hàng": 3 tile — Chứng từ bán hàng / Hàng bán bị trả lại / 📊 Báo cáo (tile Báo cáo thêm 2026-07-18) |
| ViewModel (menu) | `ViewModels/SalesViewModel.cs` | Commands: NavigateToSalesOrders/NavigateToSalesReturns/OpenReport (2026-07-18) |
| View (report filter) | `Views/SalesOrderReportFilterWindow.xaml` | Popup (`Window`, `ShowDialog`), mở rộng 2026-07-18 — "Thống kê theo" (7 kiểu, `ComboBox` thật từ 2026-07-18 thứ 2, trước đó fixed "Mặt hàng"), "Kỳ báo cáo" preset `ComboBox`, Từ/Đến `DatePicker`, Đơn vị tính/Nhóm VTHH `ComboBox`, Nhân viên/Khách hàng `AppSearchableComboBox`, `DataGrid` checklist Mặt hàng (multi-select + "Chọn tất cả"), nút "Xóa điều kiện" |
| ViewModel (report filter) | `ViewModels/SalesOrderReportFilterViewModel.cs` | Load lookups (Products/Employees/Customers) song song; derive `Units`/`Categories` distinct từ Products; `ProductItems` (`ObservableCollection<ProductCheckItem>`) lọc lại theo Unit/Category đã chọn; `SelectedPeriod` auto-fill Từ/Đến qua `ApplyPeriodPreset`; `ClearFiltersCommand`; `SubmitCommand`/`CancelCommand` set `DialogResult`; `BuildFilter()` → `SalesOrderReportFilter` |
| View (report page) | `Views/SalesOrderReportView.xaml` | Trang riêng (UserControl, navigate) — filter summary header, DataGrid dòng chi tiết, totals footer, nút In/Xuất Excel |
| ViewModel (report page) | `ViewModels/SalesOrderReportViewModel.cs` | Implements `INavigationParameterAware`; `LoadAsync` gọi `IGetSalesOrderSummaryReportUseCase` (2026-07-18, đổi từ `IGetSalesOrderReportUseCase`) → `Items` (`SalesOrderSummaryLineItem`, finest-grain triple); `RebuildDisplayRows`/`AppendGroup` group + AGGREGATE (không còn liệt kê raw) theo `CurrentFilter.ReportType`, đệ quy 1-2 cấp qua `GroupingsByType` (mỗi entry gắn `SummaryDimension` để biết cột nào hợp lệ hiển thị); `ChooseParametersCommand` (2026-07-18) mở lại `SalesOrderReportFilterWindow` ngay tại trang báo cáo; `PrintCommand`/`ExportExcelCommand` xuất `DisplayRows` (bảng tổng hợp, không còn `Lines` phẳng); `DrillDownCommand` (2026-07-31) — double-click 1 dòng → build `SalesOrderDetailFilter` từ ID lưu trên `ReportDisplayRow` + filter gốc → `NavigateTo(NavigationRoutes.SalesOrders.ReportDetail, ...)` |
| View (report detail page, 2026-07-31) | `Views/SalesOrderReportDetailView.xaml` | Drill-down target — trang riêng (UserControl, navigate), tương tự `SalesOrderReportView` nhưng KHÔNG có nút "Chọn tham số" (filter đến từ double-click, không tự chọn lại); DataGrid dòng chi tiết + totals footer + nút In/Xuất Excel |
| ViewModel (report detail page, 2026-07-31) | `ViewModels/SalesOrderReportDetailViewModel.cs` | Implements `INavigationParameterAware`, nhận `SalesOrderDetailFilter`; `LoadAsync` gọi lại `IGetSalesOrderReportUseCase` (hồi sinh — trước đó không còn ai gọi từ 2026-07-18) → `Items` (`SalesOrderReportLineItem`, dòng phẳng); `PrintCommand`/`ExportExcelCommand` riêng, không tái dùng code của `SalesOrderReportViewModel` (không có group/subtotal để xuất) |
| View (form) | `Views/SalesOrderWindow.xaml` | Form header + DataGrid lines + navigation toolbar |
| View (code-behind) | `Views/SalesOrderWindow.xaml.cs` | `OnContentRendered` → `LoadAsync` + `AddNewCommand` |
| ViewModel (form) | `ViewModels/SalesOrderViewModel.cs` | Toàn bộ state, commands, navigation, form logic; tính TotalAmount/TotalDiscount/TotalPayment |
| Domain Model (list) | `Domain/Models/SalesOrderListItem.cs` | `Status`, `StatusLabel` (📄 Ghi sổ / ⏸ Treo) |
| Domain Model (line) | `Domain/Models/SalesOrderLineItem.cs` | Observable line item với `DiscountRate` + auto-calc Amount |
| Domain Model (report filter) | `Domain/Models/SalesOrderReportFilter.cs` | POCO truyền qua navigation parameter: `ProductIds`/`ProductLabels` (list, 2026-07-18), `EmployeeId`/`CustomerId`/`Unit`/`Category`/`FromDate`/`ToDate` + label hiển thị + computed `Summary` |
| Domain Model (report detail line) | `Domain/Models/SalesOrderReportLineItem.cs` | `FromDto()`; hiển thị 1 dòng chi tiết + computed `GrandTotal = Amount + TaxAmount`. Không còn dùng bởi `SalesOrderReportViewModel` (bảng tổng hợp) từ 2026-07-18, nhưng **được `SalesOrderReportDetailViewModel` dùng lại từ 2026-07-31** cho màn drill-down "Sổ chi tiết bán hàng" |
| Domain Model (drill-down filter, 2026-07-31) | `Domain/Models/SalesOrderDetailFilter.cs` | POCO truyền qua navigation parameter khi drill-down: `Title` (label hiển thị, build sẵn từ `ReportDisplayRow`), `ProductId`/`CustomerId`/`EmployeeId` (nullable, ghi đè theo dòng vừa click), `Unit`/`Category`/`FromDate`/`ToDate` (kế thừa nguyên từ `SalesOrderReportFilter` gốc) |
| Domain Model (summary line) | `Domain/Models/SalesOrderSummaryLineItem.cs` (2026-07-18) | `FromDto(SalesOrderSummaryLineDto)`; 1 dòng = 1 triple `(product, customer, employee)` cộng dồn cả kỳ — `QuantitySold`, `SalesAmount`, `DiscountAmount`, `ReturnQuantity`, `ReturnValue`, `NetRevenue` |
| Domain Model (product checklist) | `Domain/Models/ProductCheckItem.cs` (2026-07-18) | `ObservableObject` wrapper quanh `Product` với `IsSelected` bindable cho DataGrid checkbox column |
| Domain Model (period presets) | `Domain/Models/SalesOrderReportPeriods.cs` (2026-07-18) | Static string constants + `All` list cho dropdown "Kỳ báo cáo" |
| Domain Model (report types) | `Domain/Models/SalesOrderReportTypes.cs` (2026-07-18) | Static string constants (7 kiểu) + `All` list cho dropdown "Thống kê theo" |
| Domain Model (display row) | `Domain/Models/ReportDisplayRow.cs` (2026-07-18, đổi shape sang tổng hợp; +ID fields 2026-07-31) | Row hiển thị trên DataGrid — `Aggregate(items, activeDimensions)` cộng dồn TOÀN BỘ items còn lại thành 1 dòng duy nhất (activeDimensions quyết định cột Mã/Tên hàng, Khách hàng, Nhân viên nào được điền — cột không thuộc dimension đang chọn để trống, tránh hiển thị giá trị sai/mập mờ khi 1 dòng gộp nhiều giá trị khác nhau); `Subtotal(level, dimension, groupValue, items)` — dòng cộng cấp ngoài cho type 2 vế, label chèn vào ĐÚNG cột theo `dimension` (Product/Customer/Employee), không cố định vào `ProductName`. **(2026-07-31)** thêm `ProductId`/`CustomerId`/`EmployeeId` (nullable) — `Aggregate()` tự set ID của dimension chính nó đại diện qua `IdFor()`; với report 2 vế, `RebuildDisplayRows` gọi thêm `row.SetOuterId(outerField, sample)` để dòng con biết luôn cả ID của outer dimension — phục vụ drill-down lọc theo cả 2 chiều |
| UseCase | `Domain/UseCases/GetSalesOrdersUseCase.cs` | Fetch list |
| UseCase | `Domain/UseCases/CreateSalesOrderUseCase.cs` | Pass-through → Repository |
| UseCase | `Domain/UseCases/UpdateSalesOrderUseCase.cs` | Pass-through → Repository |
| UseCase | `Domain/UseCases/DeleteSalesOrderUseCase.cs` | Pass-through → Repository |
| UseCase | `Domain/UseCases/HoldSalesOrderUseCase.cs` | PUT `/{id}/hold` → Repository |
| UseCase | `Domain/UseCases/GetNextSalesOrderCodeUseCase.cs` | Gọi `ISalesOrderRepository.GetNextCodeAsync()` |
| UseCase | `Domain/UseCases/GetSalesOrderReportUseCase.cs` | Pass-through → `ISalesOrderRepository.GetReportAsync(...)` — dùng bởi `SalesOrderReportDetailViewModel` (drill-down, 2026-07-31) |
| Repository | `Data/Repositories/SalesOrderRepository.cs` | Delegate tới Service |
| Service | `Data/Services/SalesOrderService.cs` | HttpClient typed service, 8 operations (+ `GetReportAsync`, tự build query string) + `EnsureSuccessOrThrowAsync` helper |
| DTOs | `Data/Services/Dtos/` | `SalesOrderResponseDto` (+ `status`), `CreateSalesOrderRequestDto`, `UpdateSalesOrderRequestDto`, `SalesOrderLineDto`, `SalesOrderReportLineDto` (2026-07-16) |
| View (print) | `Views/SalesOrderPrintWindow.xaml` / `.xaml.cs` | Preview + print hóa đơn bán hàng — `FlowDocument` dựng trong code-behind, không cần ViewModel riêng |

### Data Flow

```
SalesOrderListView (load on navigate)
  → SalesOrderListViewModel.LoadSalesOrdersCommand
    → IGetSalesOrdersUseCase.ExecuteAsync()
      → ISalesOrderRepository.GetAllAsync()
        → ISalesOrderService.GetAllAsync()
          → HttpClient GET /api/v1/sales-orders
          ← IEnumerable<SalesOrderResponseDto>
    → SalesOrderListItem.FromDto(dto)  ← maps Status + StatusLabel
  → ObservableCollection<SalesOrderListItem> SalesOrders populated

EditSalesOrderCommand
  → MessageBox confirm (Yes/No)
  → open SalesOrderWindow.Initialize(dto)
  → SaveAsync → POST/PUT
    → EnsureSuccessOrThrowAsync(response)
      → 2xx: success
      → 4xx: read body { "error": "..." } → throw Exception(message)
    → catch (ex): MessageBox.Show(ex.Message, "Không thể ghi sổ", Warning)

HoldSalesOrderCommand
  → ISalesOrderService.HoldAsync(id)   → PUT /api/v1/sales-orders/{id}/hold
  → Update item in _allItems + ApplyFilter

OpenReportCommand (2026-07-16, đổi sang summary-report 2026-07-18)
  → SalesOrderReportFilterWindow.ShowDialog()   ← popup, chỉ chứa filter
  → user chọn Mặt hàng(checklist)/Nhân viên/Khách hàng/ĐVT/Nhóm VTHH/Kỳ báo cáo/Từ-Đến ngày → Submit → DialogResult = true
  → window.BuildFilter() → SalesOrderReportFilter
  → _navigationService.NavigateTo(NavigationRoutes.SalesOrders.Report, filter)
    → NavigationService resolves SalesOrderReportView, sets CurrentContent
    → view.DataContext (SalesOrderReportViewModel) implements INavigationParameterAware
    → OnNavigatedTo(filter) → CurrentFilter = filter; _ = LoadAsync()
      → IGetSalesOrderSummaryReportUseCase.ExecuteAsync(productIds?, employeeId?, customerId?, unit?, category?, fromDate?, toDate?)
        → ISalesOrderRepository.GetSummaryReportAsync(...) → ISalesOrderService.GetSummaryReportAsync(...)
          → HttpClient GET /api/v1/sales-orders/summary-report?...
          ← IEnumerable<SalesOrderSummaryLineDto>
      → SalesOrderSummaryLineItem.FromDto(dto) per row → Items populated
      → RecalculateTotals() + RebuildDisplayRows() → RowsView (grouped/aggregated per ReportType)

DrillDownCommand (2026-07-31 — double-click 1 dòng trong RowsView)
  → ReportGrid_MouseDoubleClick (code-behind) đọc ReportGrid.SelectedItem as ReportDisplayRow
  → ViewModel.DrillDownCommand.Execute(row)
    → build title từ row.GroupLabel/GroupKey (outer, nếu report 2 vế) + inner dimension label + row.ProductName
    → new SalesOrderDetailFilter { ProductId = row.ProductId, CustomerId = row.CustomerId, EmployeeId = row.EmployeeId,
                                    Unit/Category/FromDate/ToDate kế thừa từ CurrentFilter }
    → _navigationService.NavigateTo(NavigationRoutes.SalesOrders.ReportDetail, detailFilter)
      → NavigationService resolves SalesOrderReportDetailView, sets CurrentContent
      → view.DataContext (SalesOrderReportDetailViewModel) implements INavigationParameterAware
      → OnNavigatedTo(filter) → Title/FilterSummary set; _ = LoadAsync()
        → IGetSalesOrderReportUseCase.ExecuteAsync(productIds?, employeeId?, customerId?, unit?, category?, fromDate?, toDate?)
          → ISalesOrderRepository.GetReportAsync(...) → ISalesOrderService.GetReportAsync(...)
            → HttpClient GET /api/v1/sales-orders/report?product_ids=&employee_id=&customer_id=&unit=&category=&from_date=&to_date=
            ← IEnumerable<SalesOrderReportLineDto>  (chỉ SalesOrderLine, KHÔNG có SalesReturnLine)
        → SalesOrderReportLineItem.FromDto(dto) per row → Items populated, totals recalculated
```

```mermaid
graph TD
    A[SalesOrderListView] --> B[SalesOrderListViewModel]
    B --> C[IGetSalesOrdersUseCase]
    B --> Ho[IHoldSalesOrderUseCase]
    B --> F[IDeleteSalesOrderUseCase]
    B --> W[SalesOrderWindow]
    W --> VM[SalesOrderViewModel]
    VM --> N[IGetNextSalesOrderCodeUseCase]
    VM --> D[ICreateSalesOrderUseCase]
    VM --> E[IUpdateSalesOrderUseCase]
    B --> RFW[SalesOrderReportFilterWindow]
    RFW --> RFVM[SalesOrderReportFilterViewModel]
    B -- NavigateTo + filter --> RV[SalesOrderReportView]
    RV --> RVM[SalesOrderReportViewModel]
    RVM --> Sum[IGetSalesOrderSummaryReportUseCase]
    RVM -- double-click row --> RDV[SalesOrderReportDetailView]
    RDV --> RDVM[SalesOrderReportDetailViewModel]
    RDVM --> Re[IGetSalesOrderReportUseCase]
    C --> J[ISalesOrderRepository]
    Ho --> J
    F --> J
    N --> J
    D --> J
    E --> J
    Sum --> J
    Re --> J
    J --> K[ISalesOrderService]
    K --> L[HttpClient → BE API]
```

---

## Key Files & Symbols

### Presentation
- [`Views/SalesOrderListView.xaml`](../Views/SalesOrderListView.xaml) — Toolbar: ➕ Thêm / ✏️ Sửa / ⏸ Treo / 🗑️ Xóa / 📊 Báo cáo; DataGrid: cột "Trạng thái" (StatusLabel, Width=100) là cột đầu tiên
- [`Views/SalesOrderWindow.xaml`](../Views/SalesOrderWindow.xaml) — Form đơn hàng: header tabs + DataGrid lines + navigation toolbar
- [`Views/SalesOrderWindow.xaml.cs`](../Views/SalesOrderWindow.xaml.cs) — `OnContentRendered` → `LoadAsync()` + `AddNewCommand.Execute(null)`
- [`ViewModels/SalesOrderListViewModel.cs`](../ViewModels/SalesOrderListViewModel.cs) — Commands: `AddSalesOrder`, `EditSalesOrder`, `HoldSalesOrder`, `DeleteSalesOrder`, `LoadSalesOrders`, `GoBack` (`OpenReport` không nằm ở đây — xem `SalesViewModel`); `EditSalesOrderAsync` hiện confirm dialog trước khi mở form
- [`Views/SalesView.xaml`](../Views/SalesView.xaml) / [`ViewModels/SalesViewModel.cs`](../ViewModels/SalesViewModel.cs) — Menu "Bán hàng" cấp cha; `OpenReportCommand` (tile "📊 Báo cáo") inject `Func<SalesOrderReportFilterWindow>` — cùng factory đã đăng ký sẵn trong DI, không cần đăng ký thêm
- [`ViewModels/SalesOrderViewModel.cs`](../ViewModels/SalesOrderViewModel.cs) — Commands: `AddNew`, `Save`, `Delete`, `NavigatePrev`, `NavigateNext`, `AddLine`, `RemoveLine`, `Cancel`, `LoadAsync2` (Refresh); `SaveAsync` catch → `MessageBox.Show(ex.Message, "Không thể ghi sổ", Warning)`; (2026-08-09) inject thêm `IGetDepositsByCustomerUseCase`/`ICreateDepositDeductionUseCase`; `_depositPickerItems` (field, rebuild trong `LoadAvailableDepositsAsync`) trộn vào `Products` qua `ResetProductFilter`/`FilterProductsByCode`/`FilterProductsByName`
- [`Views/SalesOrderReportFilterWindow.xaml`](../Views/SalesOrderReportFilterWindow.xaml) / `.xaml.cs` — Popup filter; code-behind subscribes `ViewModel.PropertyChanged` trên `DialogResult` → set `Window.DialogResult` + `Close()`; exposes `BuildFilter()` cho caller đọc sau `ShowDialog()`
- [`ViewModels/SalesOrderReportFilterViewModel.cs`](../ViewModels/SalesOrderReportFilterViewModel.cs) — `LoadLookupsCommand` (Task.WhenAll 3 lookups), `SubmitCommand`/`CancelCommand`, `BuildFilter()`
- [`Views/SalesOrderReportView.xaml`](../Views/SalesOrderReportView.xaml) / `.xaml.cs` — Trang báo cáo: filter summary, DataGrid, totals footer, nút In/Xuất Excel; code-behind trivial (`InitializeComponent()` only)
- [`ViewModels/SalesOrderReportViewModel.cs`](../ViewModels/SalesOrderReportViewModel.cs) — `OnNavigatedTo` (từ `INavigationParameterAware`) nhận `SalesOrderReportFilter` → `LoadAsync` → `RebuildDisplayRows` (2026-07-18); `PrintCommand` dựng `FlowDocument` bảng + `PrintDialog`; `ExportExcelCommand` dùng `ClosedXML.Excel.XLWorkbook` + `SaveFileDialog`; cả 2 vẫn dựa trên `Lines` (phẳng), không group

### Domain
- [`Domain/Models/SalesOrderListItem.cs`](../Domain/Models/SalesOrderListItem.cs) — `Status` (int), `StatusLabel` (`"📄 Ghi sổ" | "⏸ Treo"`), `Original` (SalesOrderResponseDto)
- [`Domain/Models/SalesOrderLineItem.cs`](../Domain/Models/SalesOrderLineItem.cs) — `INotifyPropertyChanged`; `Quantity`/`UnitPrice`/`DiscountRate` setter → `RecalculateAmount()`; (2026-08-09) thêm `IsDepositDeductionRow`/`LinkedDeposit` (`DepositResponseDto?`); `Amount` setter tự âm hoá khi `IsDepositDeductionRow`; `SelectedProduct` setter nhánh mới cho `DepositProductPickerItem`
- [`Domain/Models/DepositProductPickerItem.cs`](../Domain/Models/DepositProductPickerItem.cs) (2026-08-09) — `ISearchableItem` bọc `DepositResponseDto`; `Id` = `-Deposit.Id` (âm, tránh đụng `Product.Id`); `DisplayText = "{DocumentNumber} — Trừ cọc (còn {RemainingBalance:N0})"`
- [`Domain/Models/SalesOrderReportFilter.cs`](../Domain/Models/SalesOrderReportFilter.cs) — `ProductId`/`ProductLabel`, `EmployeeId`/`EmployeeLabel`, `CustomerId`/`CustomerLabel`, `FromDate`, `ToDate`; computed `Summary` (chuỗi "Đang lọc: ..." hoặc "Tất cả chứng từ")
- [`Domain/Models/SalesOrderReportLineItem.cs`](../Domain/Models/SalesOrderReportLineItem.cs) — `FromDto(SalesOrderReportLineDto)`; `GrandTotal => Amount + TaxAmount`
- [`Domain/UseCases/IHoldSalesOrderUseCase.cs`](../Domain/UseCases/IHoldSalesOrderUseCase.cs) — `Task<SalesOrderResponseDto> ExecuteAsync(int id, ct)`
- [`Domain/UseCases/HoldSalesOrderUseCase.cs`](../Domain/UseCases/HoldSalesOrderUseCase.cs) — delegates to `ISalesOrderRepository.HoldAsync(id, ct)`
- [`Domain/UseCases/IGetNextSalesOrderCodeUseCase.cs`](../Domain/UseCases/IGetNextSalesOrderCodeUseCase.cs) — `Task<string> ExecuteAsync(ct)`
- [`Domain/UseCases/IGetSalesOrderReportUseCase.cs`](../Domain/UseCases/IGetSalesOrderReportUseCase.cs) / `GetSalesOrderReportUseCase.cs` (2026-07-16) — thin pass-through tới `ISalesOrderRepository.GetReportAsync(...)`

### Data
- [`Data/Services/ISalesOrderService.cs`](../Data/Services/ISalesOrderService.cs) — `GetAllAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `GetNextCodeAsync`, `HoldAsync`, `GetReportAsync(productIds?, employeeId?, customerId?, unit?, category?, fromDate?, toDate?)` (2026-07-16, extended 2026-07-18; không còn dùng bởi `SalesOrderReportViewModel` từ 2026-07-18 nhưng **dùng lại bởi `SalesOrderReportDetailViewModel` từ 2026-07-31** cho drill-down), `GetSummaryReportAsync(...)` cùng tham số (2026-07-18, dùng bởi `SalesOrderReportViewModel` cho bảng tổng hợp)
- [`Data/Services/SalesOrderService.cs`](../Data/Services/SalesOrderService.cs) — HttpClient typed service; `EnsureSuccessOrThrowAsync` helper đọc body 400 → lấy `{ "error": "..." }`; `HoldAsync` → `PUT /{id}/hold`; `GetReportAsync` tự build query string thủ công (không dùng `HttpUtility`), format ngày `yyyy-MM-dd`, chỉ thêm param khi có giá trị; `productIds` gửi bằng nhiều key lặp lại (`product_ids=1&product_ids=2`); `unit`/`category` qua `Uri.EscapeDataString` (2026-07-18)
- [`Data/Services/Dtos/SalesOrderResponseDto.cs`](../Data/Services/Dtos/SalesOrderResponseDto.cs) — 19 fields snake_case + `lines[]` + `[JsonPropertyName("status")] public int Status`
- [`Data/Services/Dtos/SalesOrderReportLineDto.cs`](../Data/Services/Dtos/SalesOrderReportLineDto.cs) — mirror BE `SalesOrderReportLineDto` (16 fields snake_case)
- [`Data/Repositories/ISalesOrderRepository.cs`](../Data/Repositories/ISalesOrderRepository.cs) — `GetAllAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `GetNextCodeAsync`, `HoldAsync`, `GetReportAsync` (2026-07-16, extended 2026-07-18; dùng lại từ 2026-07-31 cho drill-down), `GetSummaryReportAsync` (2026-07-18)
- [`Domain/Models/SalesOrderDetailFilter.cs`](../Domain/Models/SalesOrderDetailFilter.cs) (2026-07-31) — `Title`, `ProductId?`/`CustomerId?`/`EmployeeId?`, `Unit?`/`Category?`/`FromDate?`/`ToDate?`; truyền qua `NavigationService.NavigateTo(NavigationRoutes.SalesOrders.ReportDetail, filter)`
- [`Views/SalesOrderReportDetailView.xaml`](../Views/SalesOrderReportDetailView.xaml) / `.xaml.cs` (2026-07-31) — trang drill-down; code-behind trivial (`InitializeComponent()` + `DataContext` only, không cần xử lý column visibility như `SalesOrderReportView`)
- [`ViewModels/SalesOrderReportDetailViewModel.cs`](../ViewModels/SalesOrderReportDetailViewModel.cs) (2026-07-31) — `OnNavigatedTo` nhận `SalesOrderDetailFilter` → `LoadAsync` gọi `IGetSalesOrderReportUseCase.ExecuteAsync(productId là mảng 1 phần tử hoặc null, employeeId, customerId, unit, category, fromDate, toDate)` → `Items` (`SalesOrderReportLineItem`); `PrintCommand`/`ExportExcelCommand` viết riêng (không group/subtotal, khác `SalesOrderReportViewModel`)
- [`Domain/Models/SalesOrderSummaryLineItem.cs`](../Domain/Models/SalesOrderSummaryLineItem.cs) / [`Domain/UseCases/IGetSalesOrderSummaryReportUseCase.cs`](../Domain/UseCases/IGetSalesOrderSummaryReportUseCase.cs) / `GetSalesOrderSummaryReportUseCase.cs` (2026-07-18) — thin pass-through tới `ISalesOrderRepository.GetSummaryReportAsync(...)`
- [`Data/Repositories/SalesOrderRepository.cs`](../Data/Repositories/SalesOrderRepository.cs) — thin delegate tới `ISalesOrderService`

---

## API Contracts

| Method | Endpoint | Output |
|--------|----------|--------|
| `GET` | `/api/v1/sales-orders` | `SalesOrderResponseDto[]` |
| `GET` | `/api/v1/sales-orders/{id}` | `SalesOrderResponseDto` / 404 |
| `GET` | `/api/v1/sales-orders/next-code` | `{ "code": "XK00006" }` |
| `POST` | `/api/v1/sales-orders` | `SalesOrderResponseDto` (201) |
| `PUT` | `/api/v1/sales-orders/{id}` | `SalesOrderResponseDto` (200) |
| `DELETE` | `/api/v1/sales-orders/{id}` | 204 |
| `PUT` | `/api/v1/sales-orders/{id}/hold` | `SalesOrderResponseDto` (200) |
| `GET` | `/api/v1/sales-orders/report?product_ids=&employee_id=&customer_id=&unit=&category=&from_date=&to_date=` | `SalesOrderReportLineDto[]` |

> `PUT /api/v1/sales-orders/{id}/confirm` **đã bị xoá** (2026-07-16) — status "Confirmed" không còn tồn tại.

---

## EnsureSuccessOrThrowAsync Pattern (2026-06-11)

Thay thế `response.EnsureSuccessStatusCode()` trong `CreateAsync` và `UpdateAsync` — đọc được error message từ BE:

```csharp
private static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, CancellationToken ct)
{
    if (response.IsSuccessStatusCode) return;
    var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(ct);
    throw new Exception(body?.Error ?? $"Lỗi {(int)response.StatusCode}");
}
private record ApiErrorResponse(
    [property: System.Text.Json.Serialization.JsonPropertyName("error")] string? Error);
```

`SalesOrderViewModel.SaveAsync`:
```csharp
catch (Exception ex)
{
    MessageBox.Show(ex.Message, "Không thể ghi sổ", MessageBoxButton.OK, MessageBoxImage.Warning);
}
```

---

## ViewModel State Machine

### SalesOrderListViewModel

| State | Điều kiện | Hành động |
|-------|-----------|-----------|
| Loading | `IsLoading = true` | DataGrid bị che bởi overlay |
| Error | `HasError = true` | Error banner hiện `ErrorMessage` |
| No selection | `SelectedOrder == null` | Edit/Hold/Delete buttons disabled |
| Status = 0 (Normal, "📄 Ghi sổ") | — | Cả 3 buttons enabled |
| Status = 1 (Held, "⏸ Treo") | — | Hold vẫn khả dụng (toggle) |

### SalesOrderViewModel (Form)

| State | `IsEditing` | `CurrentOrder` | Form |
|-------|-------------|----------------|------|
| Idle (xem record) | `false` | set | Read-only |
| Thêm mới | `true` | `null` | Editable, form cleared |
| Đang sửa | `true` | set | Editable |
| Saving | `IsBusy = true` | — | Disabled |
| Error | `HasError = true` | — | Error banner hiển thị |

---

## Key ViewModel Logic

### Sinh số chứng từ (2026-05-23 — đã refactor)

Trước đây: tính `max` từ `_orderListCache` (~900ms). Sau khi refactor: gọi BE endpoint lightweight (~220ms):

```csharp
_nextDocumentNumber = await _getNextCode.ExecuteAsync(ct);
private string GenerateNextDocumentNumber() => _nextDocumentNumber;
```

### Tính tổng tiền footer (2026-07-15: thêm TotalTaxAmount + GrandTotal)
```csharp
var gross      = Lines.Sum(l => (decimal)l.Quantity * l.UnitPrice);
TotalAmount    = gross;
TotalDiscount  = Lines.Sum(l => (decimal)l.Quantity * l.UnitPrice * clamp(l.DiscountRate) / 100m);
TotalPayment   = gross - TotalDiscount;
TotalTaxAmount = Lines.Sum(l => l.TaxAmount);
GrandTotal     = TotalPayment + TotalTaxAmount;
```

### Auto-fill thuế theo sản phẩm (2026-07-15)
```csharp
// SalesOrderLineItem.SelectedProduct setter
if (value is Product p)
{
    ...
    TaxRate = SalesOrderTaxCalculator.ToPercent(p.VatRate);
}

// RecalculateAmount() — tách riêng RecalculateTax() để TaxRate setter
// không ghi đè Amount (vốn có thể đã được set authoritative từ BE)
private void RecalculateAmount()
{
    Amount = Quantity * UnitPrice * (1 - Math.Max(0, Math.Min(100, DiscountRate)) / 100m);
    RecalculateTax();
}
private void RecalculateTax() => TaxAmount = Amount * Math.Max(0, TaxRate) / 100m;
```

### Auto-fill khi chọn khách hàng + auto-select NV bán hàng (2026-06-11, fixed 2026-07-15)
```csharp
partial void OnSelectedCustomerChanged(ISearchableItem? value)
{
    if (value is Customer c)
    {
        Description = $"Bán hàng {c.Name}";
        if (c.SaleCareEmployeeId.HasValue)
        {
            var matched = Employees.FirstOrDefault(e => e.Id == c.SaleCareEmployeeId.Value);
            if (matched is not null)
                SelectedEmployee = matched;
        }
    }
}
```

**Fixed 2026-07-15:** Bug "chọn khách hàng nhưng không load nhân viên" — nguyên nhân là match theo `Employee.Name == Customer.SaleCare` (string, case-insensitive) fail âm thầm khi tên không khớp tuyệt đối (dư khoảng trắng, đổi tên NV, NV bị xóa). Đổi `Customer.SaleCare` (string) → `Customer.SaleCareEmployeeId` (int? FK), match bằng Id — không còn phụ thuộc chính tả. Nếu khách hàng chưa có `SaleCareEmployeeId` → NV bán hàng để trống, không có fallback tự chọn NV đang đăng nhập (quyết định có chủ đích — WPF chưa có cơ chế map user đăng nhập → Employee).

### Confirm dialog trước khi sửa (2026-06-11)
```csharp
[RelayCommand(CanExecute = nameof(HasSelection))]
private async Task EditSalesOrderAsync(CancellationToken ct = default)
{
    if (SelectedOrder is null) return;
    var confirm = MessageBox.Show(
        $"Bạn có chắc muốn chỉnh sửa chứng từ '{SelectedOrder.DocumentNumber}'?",
        "Xác nhận chỉnh sửa", MessageBoxButton.YesNo, MessageBoxImage.Question);
    if (confirm != MessageBoxResult.Yes) return;
    // open form...
}
```

### Hold command (2026-06-11, Confirm removed 2026-07-16)
```csharp
[RelayCommand(CanExecute = nameof(HasSelection))]
private async Task HoldSalesOrderAsync(CancellationToken ct = default)
{
    var updated = await _holdOrder.ExecuteAsync(SelectedOrder!.Id, ct);
    // replace item in _allItems + ApplyFilter
}
```

> `ConfirmSalesOrderAsync` / `ConfirmOrderAsync`, `IConfirmSalesOrderUseCase`, `ISalesOrderRepository.ConfirmAsync`, `ISalesOrderService.ConfirmAsync`, và endpoint `PUT /{id}/confirm` đã bị xoá hoàn toàn (2026-07-16) — status "Confirmed" (2) không còn tồn tại, chỉ còn `0` (Normal, nhãn "📄 Ghi sổ") và `1` (Held, "⏸ Treo").

### In hóa đơn bán hàng sau khi Ghi sổ (2026-07-15)

Sau khi `SaveAsync` tạo/cập nhật đơn thành công → tự động mở `SalesOrderPrintWindow` (modal) hiển thị preview hóa đơn, trước khi đóng `SalesOrderWindow`:

```csharp
StopDirtyTracking();
OrderSaved?.Invoke();
IsBusy = false;

ShowPrintPreview(result);   // mở SalesOrderPrintWindow.ShowDialog()

RequestClose?.Invoke();
```

`SalesOrderPrintWindow` dựng `FlowDocument` trong code-behind (không có ViewModel riêng — feature nhỏ, dữ liệu chỉ đọc từ `SalesOrderResponseDto` truyền vào qua `Initialize()`):
- Header công ty (tên, địa chỉ, MST, tel/website, số tài khoản) — **hard-code trong code-behind**, hệ thống chỉ phục vụ 1 công ty nên không cần bảng cấu hình riêng.
- `Điện thoại`/`Địa chỉ` khách hàng lấy từ `SelectedCustomer` (cast sang `Customer` concrete model) tại thời điểm Ghi sổ — **không có trong `SalesOrderResponseDto`**.
- Cột `THUẾ SUẤT` = `line.TaxRate` thật (denormalized từ `Product.VatRate` — xem "Tính thuế theo sản phẩm" 2026-07-15). `TỔNG CỘNG` mỗi dòng = `line.Amount + line.TaxAmount`; `Tổng tiền thanh toán` = `order.GrandTotal` (BE tính). ~~Trước 2026-07-15 dùng hằng số 8% cố định vì `SalesOrder` chưa lưu thuế — đã bỏ~~.
- Dòng "Người viết hóa đơn" ở footer để trống — nhân viên ký tay, không tự điền NV bán hàng (quyết định có chủ đích, tránh nhầm giữa NV bán hàng và người thực sự viết hóa đơn).
- **Hàng khuyến mại (2026-07-25)**: dòng có `line.IsPromotion == true` chỉ in `STT`/`Tên sản phẩm`/`SL` — 5 cột còn lại (`ĐƠN GIÁ`/`CK (%)`/`THÀNH TIỀN`/`THUẾ SUẤT`/`TỔNG CỘNG`) để trống thay vì hiện `"0"`/`"0%"` (đều = 0 do BE ép giá/CK/thuế về 0 cho hàng KM — xem Business Rules "Hàng khuyến mại → giá/CK/thuế = 0").
- Nút "🖨️ In" gọi `PrintDialog` + `FlowDocument.DocumentPaginator`; nút "✖️ Đóng" chỉ đóng preview, không huỷ đơn đã lưu.
- DI: `AddTransient<SalesOrderPrintWindow>()` + `AddTransient<Func<SalesOrderPrintWindow>>()` trong `HomeServiceCollectionExtensions.cs`, cùng pattern với `EmployeeFormWindow`/`CustomerFormWindow`.

#### Nút "In Hoá Đơn" thủ công trên toolbar popup (2026-08-05)

Trước đây preview hoá đơn chỉ tự mở đúng 1 lần ngay sau khi Ghi sổ thành công — không có cách nào in lại/in thử 1 chứng từ khi đang ở trạng thái "mới" (chưa Ghi sổ) dù đã nhập đủ dòng sản phẩm. Thêm nút "🖨️ In Hoá Đơn" trên toolbar `SalesOrderWindow` (cạnh "↩️ Hoàn"/"✖️ Đóng", nhóm luôn hiển thị), tái dùng nguyên `SalesOrderPrintWindow` đã có, không thêm hạ tầng in mới:

```csharp
// SalesOrderViewModel.cs
private bool CanPrint => Lines.Any(l => l.ProductId > 0);

[RelayCommand(CanExecute = nameof(CanPrint))]
private void Print()
{
    if (!CanPrint) return;
    ShowPrintPreview(BuildPreviewOrderDto());
}
```

Điều kiện bật nút là **có ít nhất 1 dòng đã chọn sản phẩm** (`ProductId > 0`), KHÔNG yêu cầu đã Ghi sổ — khác với "⏸ Treo" (`HasExistingOrder`, chỉ áp dụng chứng từ đã tồn tại trên BE). `PrintCommand.NotifyCanExecuteChanged()` được gọi mỗi khi dòng thêm/bớt (`Lines.CollectionChanged`) hoặc 1 field trên dòng đổi (qua helper chung `OnLinesOrTotalsChanged()`, thay `RecalculateTotals()` gọi trực tiếp trước đây).

`BuildPreviewOrderDto()` dựng `SalesOrderResponseDto` **thuần từ dữ liệu đang hiển thị trên form** (không gọi BE) — dùng đúng các field tổng đã tính sẵn client-side (`TotalPayment`/`TotalTaxAmount`/`GrandTotal` từ `RecalculateTotals()`) và `Lines.Select(ToLineDto)`. Nếu đã có `CurrentOrder` (đơn đã lưu), vẫn ưu tiên dữ liệu form hiện tại thay vì bản cũ đã lưu (phòng trường hợp đang sửa dở chưa bấm Ghi sổ) — chỉ giữ `Id`/`CreatedAt`/`Status` từ `CurrentOrder` để hiển thị đúng số chứng từ/trạng thái. Không đổi BE, không đổi layout hoá đơn.

#### Đổi khổ giấy in hoá đơn: A5 → A4 → quay lại A5 (2026-08-05)

Thử đổi sang A4 (210×297mm) dựa trên suy đoán từ ảnh mẫu MISA tham chiếu, nhưng user xác nhận lại khổ đúng vẫn là **A5** (148×210mm) — revert `A5PageWidth`/`A5PageHeight` về 148×210mm, `PrintTicket.PageMediaSize` về `PageMediaSizeName.ISOA5`.

#### Fix preview hóa đơn ngắn nhìn giống hình chữ nhật nằm ngang (2026-08-05)

Phát hiện qua đổi A4 tạm thời: `FlowDocumentScrollViewer` (dùng cho ô xem trước trong app, khác với in thật dùng `DocumentPaginator`) chỉ dùng `PageWidth`/`ColumnWidth` để giới hạn bề ngang xuống dòng — chiều cao **tự co theo đúng nội dung**, không tự kéo nền trắng ra đủ `PageHeight`. Hóa đơn ít dòng sản phẩm (vd 1 dòng) vì vậy hiển thị như hình chữ nhật nằm ngang thay vì tờ giấy đứng cao, dù bản in thật vẫn ra đúng khổ A5 portrait (in dùng `DocumentPaginator`, có tôn trọng `PageHeight`, khác `FlowDocumentScrollViewer`).

Fix: thêm `EstimateContentHeight(int lineCount)` — ước lượng thô chiều cao nội dung theo số dòng sản phẩm (cộng các hằng số cho header/tiêu đề/thông tin KH/bảng/tổng tiền/ghi chú/chữ ký), rồi chèn 1 `BlockUIContainer` chứa `Border` vô hình (`MinHeight = Math.Max(0, A5PageHeight - estimatedContentHeight)`) làm block cuối cùng của `content` — bù đủ chiều cao còn thiếu để preview luôn nhìn giống 1 trang A5 đứng. Đây chỉ là ước lượng gần đúng (WPF `Block`/`TableCell` không expose được chiều cao đã render thật, không có cách đo chính xác dễ dàng) — hóa đơn dài hơn 1 trang không bị ảnh hưởng (`Math.Max(0, ...)` kẹp về 0, không trừ âm).

#### Fix mép phải "Tổng tiền thanh toán"/"GHI CHÚ ĐƠN HÀNG" lệch so với bảng sản phẩm (2026-08-05)

`totalTable`/`noteTable` (2 khung có viền đen bên dưới bảng sản phẩm) trước đó dùng `new TableColumn()` không set `Width` — tự giãn hết chiều ngang khung chứa, RỘNG HƠN bảng sản phẩm (vốn set cứng tổng 8 cột = 490 DIU qua mảng `{ 21, 152, 28, 62, 41, 69, 48, 69 }`) → mép phải 2 khung này lệch ra ngoài so với bảng sản phẩm phía trên. Tách mảng width thành `ProductTableColumnWidths` (hằng số dùng chung, nguồn sự thật duy nhất) + `ProductTableWidth = ProductTableColumnWidths.Sum()` (= 490), rồi set `totalTable`/`noteTable` cùng `Width = ProductTableWidth` — mép phải giờ thẳng hàng với bảng sản phẩm. (`deliveryPaymentTable` — "PT giao hàng"/"PT thanh toán" — vốn đã đúng 245+245=490 từ trước, không cần sửa.)

#### 3 fix layout hoá đơn theo mẫu MISA tham chiếu (2026-08-05)

So sánh với 1 ảnh chụp hóa đơn MISA tham chiếu, phát hiện + sửa 3 điểm khác biệt trong `BuildInvoiceDocument()`:

- **Tiêu đề "HÓA ĐƠN BÁN HÀNG" bị lệch trái**: `titleTable` cũ chỉ có 2 cột bằng nhau (tiêu đề `TextAlignment.Center` trong cột 1, "Số HĐ" cột 2) → tâm chữ tiêu đề rơi vào ~25% chiều rộng trang thay vì đúng giữa. Sửa thành 3 cột: đệm rỗng (`140px`) | tiêu đề (giữa, `Auto`) | "Số HĐ" (`140px`) — cột đệm trái bằng đúng cột phải để tiêu đề được bao đối xứng, căn giữa đúng theo cả trang.
- **Cột "CK (%)" thiếu số 0**: đổi format từ `"0.##"` (bỏ số 0 thừa, vd `35%`) sang `"N2"` theo culture `vi-VN` (vd `40,00%`) — khớp cách hiển thị 2 số thập phân trong mẫu tham chiếu.
- **Tên khách hàng chưa đủ đậm**: `FontWeight.SemiBold` → `FontWeight.Bold`.
- **"PT giao hàng"/"PT thanh toán" bị xô lệch**: trước đây nối 1 chuỗi `$"PT giao hàng: {x}      PT thanh toán: {y}"` với khoảng trắng cứng — vị trí "PT thanh toán" trôi theo độ dài `DeliveryMethod`. Đổi sang bảng 2 cột cố định (`245px`/`245px`), mỗi label/giá trị 1 cell riêng — vị trí "PT thanh toán" giờ luôn cố định.

Không đổi BE, không đổi DTO — thuần chỉnh layout `FlowDocument` trong `SalesOrderPrintWindow.xaml.cs`.

#### Gộp "Tổng tiền thanh toán"/"GHI CHÚ ĐƠN HÀNG" vào chung bảng sản phẩm — hết khoảng cách giữa các hàng (2026-08-06)

Fix trước đó (2026-08-05, mục ngay trên) chỉnh cho mép PHẢI của `totalTable`/`noteTable` thẳng hàng với bảng sản phẩm, nhưng cả 3 vẫn là **3 `Table` riêng biệt** xếp chồng — mỗi bảng có viền ngoài (border) riêng của chính nó, nên dù `Margin=0` giữa các bảng, viền trên/dưới của 2 bảng liền kề vẫn render thành 2 đường viền song song sát nhau thay vì 1 đường liền — nhìn giống có khoảng cách/đường viền đôi giữa dòng sản phẩm cuối, dòng "Tổng tiền thanh toán", và dòng "GHI CHÚ ĐƠN HÀNG".

Fix triệt để: xoá hẳn `totalTable`/`noteTable` (và hằng số `ProductTableWidth` không còn ai dùng) — thêm "Tổng tiền thanh toán" và "GHI CHÚ ĐƠN HÀNG" làm **2 `TableRow` cuối cùng của CHÍNH bảng sản phẩm** (`rowGroup` dùng chung với header row + các data row), mỗi hàng 1 `TableCell` duy nhất với `ColumnSpan = ProductTableColumnWidths.Length` (= 8) để chiếm hết chiều ngang. Vì giờ là hàng của cùng 1 `Table` (`CellSpacing = 0`), viền các hàng chạm trực tiếp vào nhau — không còn viền đôi/khoảng trắng. Không đổi BE, không đổi DTO — thuần chỉnh `BuildInvoiceDocument()` trong `SalesOrderPrintWindow.xaml.cs`. WPF build 0 lỗi.

#### Redesign layout theo ảnh tham chiếu (2026-07-25)

Theo yêu cầu khớp 1 mẫu hóa đơn tham chiếu (ảnh chụp hóa đơn thật của công ty), `BuildInvoiceDocument()` được cấu trúc lại — vẫn cùng 1 file, không thêm ViewModel/dependency mới ngoài asset logo:

- **Logo công ty**: copy file gốc (`lg LM đen@4x.png`, 15419×5029px) vào `Assets/Images/lamour-logo.png` trong project, đăng ký `<Resource Include="Assets\Images\lamour-logo.png" />` trong `DesktopLamour.csproj`, load qua `new BitmapImage(new Uri("pack://application:,,,/Assets/Images/lamour-logo.png"))`, hiển thị 150×49 (`Stretch=Uniform`) trong `Image` control bọc bởi `BlockUIContainer`.
- **Header đổi từ center 1 cột → logo trái + info bên cạnh**: trước đó toàn bộ 5 dòng công ty đều `TextAlignment.Center` trong 1 cột duy nhất — giờ logo nằm bên trái, tên/địa chỉ/MST/tel/STK căn trái ngay cạnh. **Bản đầu tiên (2026-07-25) dùng `Table` 2 cột (logo `160px` trái, info `*` phải) — đã bị revert, xem bug fix bên dưới.**
- **Khung viền ngoài**: toàn bộ nội dung hóa đơn (trừ chính bản thân `frame`) được add vào `content.Blocks` — `content` là 1 `TableCell` duy nhất của 1 `Table` 1-ô (`frame`), có `BorderBrush = #9DC1E0` (`OuterBorderBrush`, xanh nhạt), `BorderThickness = 1.2`, `Padding = 20`. Đây là kỹ thuật đứng để giả lập "border quanh cả trang" mà `FlowDocument` không hỗ trợ trực tiếp (`Border` UIElement chỉ nhận 1 child, không chứa được nhiều `Block` — nên phải mượn `TableCell.Blocks` vốn là 1 `BlockCollection` thật).
- **"GHI CHÚ ĐƠN HÀNG" luôn hiển thị**: trước đây `if (!string.IsNullOrWhiteSpace(order.Notes))` mới add — giờ luôn render 1 `Table` 1-ô có border đen 0.5px, label bold + nội dung (rỗng nếu `order.Notes == null`), khớp bố cục ảnh tham chiếu (ô luôn hiện dù trống).
- **"Tổng tiền thanh toán" cũng có border**: bọc trong `Table` 1-ô cùng kiểu border với dòng Ghi chú (trước đây chỉ là `Paragraph` trần không viền).
- **Bỏ toàn bộ spacing giữa các section**: `Margin` của `headerTable`/`titleTable`/dòng info cuối cùng của khách hàng/`table` (dòng sản phẩm)/`totalTable`/`noteTable` đều đổi về `Thickness(0)` — Header, Tiêu đề, Thông tin KH, Bảng sản phẩm, Tổng tiền thanh toán, Ghi chú giờ nằm liền kề nhau, border chạm trực tiếp (không còn khoảng trắng giữa các khối). Khoảng trắng trước dòng "Ngày ... Tháng ... Năm ..." và trước bảng chữ ký **vẫn giữ nguyên** (`Margin(0,4,0,40)`) — đây là khoảng trống có chủ đích để dành chỗ ký tay, không phải phần dư cần bỏ.
- **Known gap (chưa xử lý)**: ảnh tham chiếu để **trống** ô `CK (%)`/`THUẾ SUẤT` khi giá trị = 0%, còn code hiện tại vẫn in `"0%"` — nằm ngoài phạm vi đã chốt với user (chỉ sửa logo/header/khung viền/spacing), giữ nguyên hành vi cũ.

#### Bug fix: header logo render sai — `Table` lồng nhau → `Floater` (2026-07-25)

Bản đầu tiên của header logo (mục trên) dùng 1 `Table` 2 cột lồng bên trong `content` (chính nó cũng là 1 `TableCell` của `frame` — bảng bọc khung viền ngoài). Khi test thật trên Windows (không test được qua preview HTML mockup), cột info (`Width = GridLength(1, GridUnitType.Star)`) bị đo ra gần như **0px** — toàn bộ dòng "CÔNG TY TNHH..." bị wrap từng **1 ký tự/dòng**, xếp dọc theo mép phải trang thay vì nằm ngang cạnh logo. Root cause: `Table` lồng trong `Table` với cột `Star` không có cột ngoài `Width` tường minh là 1 pattern không ổn định trong `FlowDocument` — cùng họ bug với vụ Grid `Auto`/`Star` đo ra 0 đã gặp ở `SalesOrderWindow.xaml` (xem mục layout 2026-07-25 bên dưới), lần này ở tầng `Table`/`TableColumn` thay vì `Grid`/`RowDefinition`.

Fix: bỏ hẳn `Table` lồng nhau, thay bằng `System.Windows.Documents.Floater` — cơ chế `FlowDocument` được thiết kế riêng cho "ảnh trôi nổi 1 bên + chữ tự bọc quanh" (giống `float` trong CSS), không có failure mode kể trên:
```csharp
var logoFloater = new Floater
{
    Width               = 170,
    HorizontalAlignment = HorizontalAlignment.Left,
    Margin              = new Thickness(0, 0, 14, 8),
};
logoFloater.Blocks.Add(new BlockUIContainer(logoImage));

var headerPara = new Paragraph();
headerPara.Inlines.Add(logoFloater);                 // Floater phải nằm trong Paragraph.Inlines (kế thừa Inline)
headerPara.Inlines.Add(new Bold(new Run("CÔNG TY...")));
headerPara.Inlines.Add(new LineBreak());
headerPara.Inlines.Add(new Run("Số 110/20/38 ..."));
// ... các dòng còn lại nối bằng LineBreak(), không còn TableCell/LeftLine() riêng
```
`LeftLine()` helper (dùng cho `TableCell` cũ) đã xóa vì không còn nơi nào gọi. Không có BE change nào (thuần bug UI). WPF build 0 lỗi.

### Báo cáo bán hàng (2026-07-16, di chuyển lên `SalesView` 2026-07-18; 2026-08-22: thử chuyển xuống `SalesOrderListView` rồi đảo ngược lại `SalesView` trong ngày theo yêu cầu — vị trí cuối cùng: tile trên `SalesView`)

**UX flow (hiện tại):** ô "📊 Báo cáo" là 1 tile trên `SalesView` (màn hình menu "Bán hàng", vào từ Trang chủ → 🛒 Bán hàng) → mở `SalesOrderReportFilterWindow` (popup, `ShowDialog`, chỉ chứa filter — không hiển thị kết quả trong popup) → chọn Mặt hàng/Nhân viên/Khách hàng (optional, `AppSearchableComboBox` tái dùng `IGetProductsUseCase`/`IGetEmployeesUseCase`/`IGetCustomersUseCase` đã có sẵn) + Từ ngày/Đến ngày (optional) → "Đồng ý" → popup đóng → điều hướng sang `SalesOrderReportView` (trang riêng, không phải popup) hiển thị DataGrid dòng chi tiết khớp filter + totals footer + nút In/Xuất Excel.

> **2026-07-18:** `OpenReportCommand` được di chuyển từ `SalesOrderListViewModel` (toolbar của `SalesOrderListView`, bên trong "Chứng từ bán hàng") sang `SalesViewModel` (tile trên màn hình menu "Bán hàng" cấp cha) — theo yêu cầu để nút Báo cáo dễ thấy hơn, không cần vào sâu "Chứng từ bán hàng" trước.

> **2026-08-22 (chuyển xuống rồi đảo ngược lại, cùng ngày):** Ban đầu chuyển `OpenReportCommand` xuống `SalesOrderListViewModel`/toolbar `SalesOrderListView` theo 1 yêu cầu đọc nhầm ý ("Bán hàng" xuất hiện 2 lần trong câu, tưởng là 2 màn khác nhau) — user phản hồi ngay sau khi thấy `SalesView` (hub, vào từ Trang chủ) không còn hiện Báo cáo, yêu cầu trả về đúng vị trí cũ. Chuyển lại `OpenReportCommand` (+ `Func<SalesOrderReportFilterWindow>` factory) về `SalesViewModel`/tile trên `SalesView`, xoá nút khỏi toolbar `SalesOrderListView` — kết quả cuối cùng y hệt trạng thái từ 2026-07-18, không đổi gì so với trước khi có toàn bộ đợt sửa 2026-08-22 này.

```csharp
// SalesViewModel (giữ nguyên từ 2026-07-18 — không đổi sau đợt sửa/đảo ngược 2026-08-22)
[RelayCommand]
private void OpenReport()
{
    var window = _reportFilterWindowFactory();
    if (window.ShowDialog() == true)
    {
        var filter = window.BuildFilter();
        _navigationService.NavigateTo(NavigationRoutes.SalesOrders.Report, filter);
    }
}
```

**Kiến trúc: fix gap "parameterized navigation" (lần đầu tiên được dùng thật)**

`INavigationService.NavigateTo(string viewName, object parameter)` đã được khai báo từ trước nhưng implementation trong `NavigationService.cs` chỉ là stub bỏ qua `parameter`:
```csharp
// TRƯỚC (stub, mọi feature khác chỉ dùng NavigateTo(viewName) 1 tham số)
public void NavigateTo(string viewName, object parameter)
{
    // Parameter-aware navigation can be extended here
    NavigateTo(viewName);
}
```
Đây là feature đầu tiên thực sự cần truyền dữ liệu qua navigation, nên đã hiện thực hoá overload này bằng một interface nhỏ mới, `Core/Navigation/INavigationParameterAware.cs`:
```csharp
public interface INavigationParameterAware
{
    void OnNavigatedTo(object? parameter);
}
```
```csharp
// SAU — NavigationService.cs
public void NavigateTo(string viewName, object parameter)
{
    NavigateTo(viewName);
    if (_mainWindowViewModel?.CurrentContent is FrameworkElement { DataContext: INavigationParameterAware aware })
        aware.OnNavigatedTo(parameter);
}
```
`SalesOrderReportViewModel` là ViewModel đầu tiên implement `INavigationParameterAware`:
```csharp
public void OnNavigatedTo(object? parameter)
{
    if (parameter is not SalesOrderReportFilter filter) return;
    CurrentFilter = filter;
    _ = LoadAsync();   // OnNavigatedTo không async được — fire-and-forget
}
```
Route mới: `NavigationRoutes.SalesOrders.Report = "SalesOrderReportView"`, thêm case trong `NavigationService.ResolveView`.

**In báo cáo** — tái dùng đúng pattern `SalesOrderPrintWindow` (`FlowDocument` + `PrintDialog`, không thư viện ngoài) nhưng dựng bảng nhiều dòng thay vì hoá đơn 1 chứng từ; có `TableRow` tổng cộng cuối bảng (`TotalsRow()`).

**Xuất Excel** — cần thêm dependency mới **`ClosedXML` 0.105.0** vào `DesktopLamour.csproj` (trước đây chỉ BE dùng ClosedXML để đọc import Excel khách hàng, đây là lần đầu WPF client tự ghi file Excel). `ExportExcelCommand` dùng `Microsoft.Win32.SaveFileDialog` + `ClosedXML.Excel.XLWorkbook`, ghi 1 sheet với header + data rows + dòng tổng bôi đậm, `AdjustToContents()`.

> ⚠️ Lưu ý implementation: bản ghi cuối (`TotalsRow()`) trong `FlowDocument` dùng `TableCell` nối tiếp (sequential append), khác với Excel export dùng `worksheet.Cell(row, col)` (địa chỉ tuyệt đối theo cột) — 2 cách này **không tự động đồng bộ layout**. Cell đầu tiên của `TotalsRow()` có `ColumnSpan = 4` (gộp 4 cột đầu) nên phải chèn đúng số cell rỗng tiếp theo để các cột số liệu (SL/Thành tiền/Thuế/Tổng cộng) không bị lệch cột — đã tự verify và fix 1 lần trong quá trình implement (thiếu 1 cell rỗng làm lệch toàn bộ số liệu sang trái 1 cột khi in).

### Drill-down: báo cáo tổng hợp → "Sổ chi tiết bán hàng" (2026-07-31)

**UX flow:** double-click bất kỳ dòng nào trong `ReportGrid` (báo cáo tổng hợp) → mở trang riêng "Sổ chi tiết bán hàng" (`SalesOrderReportDetailView`) liệt kê từng chứng từ/dòng bán hàng khớp đúng dòng vừa click, giống mẫu tham chiếu MISA "Tổng hợp bán hàng theo nhóm khách hàng" → double-click 1 nhóm → "Sổ chi tiết bán hàng".

**Vì sao không cần đổi BE:** endpoint cấp DÒNG `GET /api/v1/sales-orders/report` đã tồn tại sẵn từ 2026-07-16 nhưng bị bỏ rơi khi màn hình báo cáo đổi sang bảng tổng hợp (2026-07-18) — không còn WPF component nào gọi tới nó nữa (`Domain/Models/SalesOrderReportLineItem.cs`, `IGetSalesOrderReportUseCase`, `ISalesOrderService.GetReportAsync` đều bị bỏ không dùng, được note "LEGACY" trong doc trước đây). Tính năng này **hồi sinh** toàn bộ layer đó cho đúng use case của nó — chi tiết cấp dòng — thay vì xóa đi.

**ID plumbing — biết dòng tổng hợp đại diện cho ai:** `ReportDisplayRow` (trước đây chỉ có `ProductCode`/`ProductName` làm "identity" chung, không phân biệt được nó là Product hay Customer hay Employee ở tầng ID) được thêm 3 field `ProductId?`/`CustomerId?`/`EmployeeId?`:
```csharp
// ReportDisplayRow.Aggregate() — tự set ID của dimension NÓ đại diện (inner dimension với report 2 vế)
row.SetId(identityField, IdFor(identityField, first));

// SalesOrderReportViewModel.RebuildDisplayRows() — với report 2 vế, set thêm ID của OUTER dimension
if (isNested)
{
    row.GroupKey   = dimensions[0].Key(groupItems[0]);
    row.GroupLabel = ColumnLabelFor(dimensions[0].Field);
    row.SetOuterId(dimensions[0].Field, groupItems[0]);   // mới — cùng lúc với GroupKey/GroupLabel
}
```
Nhờ vậy 1 dòng con trong report "Khách hàng & mặt hàng" biết luôn cả `CustomerId` (outer) lẫn `ProductId` (inner) — double-click dòng đó lọc được theo **cả 2 chiều** thay vì chỉ 1.

**DrillDownCommand** (`SalesOrderReportViewModel`):
```csharp
[RelayCommand]
private void DrillDown(ReportDisplayRow? row)
{
    if (row is null) return;

    var dimensions = GroupingsByType[CurrentFilter?.ReportType ?? SalesOrderReportTypes.ByProduct];
    var innerLabel = ColumnLabelFor(dimensions[^1].Field);
    var title = row.GroupLabel is not null
        ? $"{row.GroupLabel}: {row.GroupKey}  —  {innerLabel}: {row.ProductName}"
        : $"{innerLabel}: {row.ProductName}";

    var detailFilter = new SalesOrderDetailFilter
    {
        Title = title,
        ProductId = row.ProductId, CustomerId = row.CustomerId, EmployeeId = row.EmployeeId,
        Unit = CurrentFilter?.Unit, Category = CurrentFilter?.Category,
        FromDate = CurrentFilter?.FromDate, ToDate = CurrentFilter?.ToDate,
    };
    _navigationService.NavigateTo(NavigationRoutes.SalesOrders.ReportDetail, detailFilter);
}
```
Ngày/ĐVT/Nhóm VTHH kế thừa nguyên từ `CurrentFilter` của báo cáo tổng hợp — chỉ `ProductId`/`CustomerId`/`EmployeeId` đổi theo dòng vừa click. Trigger: `ReportGrid.MouseDoubleClick` (code-behind) đọc `SelectedItem as ReportDisplayRow` rồi gọi command — double-click trúng dòng GROUP HEADER (Expander của report 2 chiều) sẽ **không kích hoạt** nếu trước đó chưa từng chọn dòng nào (Expander không phải 1 data row thật trong `DataGrid.SelectedItem`); nếu đã lỡ chọn 1 dòng khác trước đó thì double-click header sẽ dùng lại selection cũ — edge case đã biết, chưa chặn (chưa yêu cầu).

**Route mới:** `NavigationRoutes.SalesOrders.ReportDetail = "SalesOrderReportDetailView"`, thêm case trong `NavigationService.ResolveView`; DI 2 dòng mới (`SalesOrderReportDetailView`/`ViewModel`) trong `HomeServiceCollectionExtensions.cs` — không cần đăng ký lại `IGetSalesOrderReportUseCase` (đã có sẵn từ 2026-07-16).

**Trang "Sổ chi tiết bán hàng"** (`SalesOrderReportDetailView`/`ViewModel`) — cấu trúc tương tự `SalesOrderReportView` (title + filter summary + DataGrid phẳng + totals footer + In/Xuất Excel) nhưng KHÔNG có nút "Chọn tham số" (filter đến từ dòng vừa click, không tự chọn lại) và DataGrid không group/subtotal (mỗi dòng = 1 dòng chứng từ thật, dùng lại `SalesOrderReportLineItem`).

**Known gap — chưa gộp Hàng bán bị trả lại:** `GET /report` chỉ trả `SalesOrderLine`, không có `SalesReturnLine` (khác `/summary-report` đã gộp cả 2 từ 2026-07-18). Nếu khách/sản phẩm/nhân viên đó có phát sinh trả lại trong kỳ, tổng số ở "Sổ chi tiết" sẽ KHÔNG khớp tuyệt đối với "Doanh thu thuần" ở báo cáo tổng hợp. Đã note với user, chưa xử lý (phạm vi đã chốt trước khi implement) — muốn đầy đủ thì cần thêm bước merge `ISalesReturnRepository.GetReportLinesAsync` phía BE, tương tự cách `GetSalesOrderSummaryReportUseCase` đã làm.

### `SalesOrderWindow` — layout khu vực "Hàng tiền" + Footer (2026-07-25)

Hai vấn đề **độc lập nhau** được báo cáo cùng lúc trên `SalesOrderWindow.xaml`:

**1. DataGrid không hiện (xem Known Issues #7 — còn OPEN)** — pre-existing, không liên quan code mới, ảnh hưởng cả đơn mới lẫn đơn cũ, không crash. Nghi vấn rendering-tier của UTM VM, đang chờ user test registry key `DisableHWAcceleration` để xác nhận trước khi thêm fix vào code.

**2. Khoảng trắng lớn giữa vùng "Hàng tiền" và footer "Tổng tiền hàng"** — xuất hiện khi cửa sổ bị resize/maximize to hơn kích thước mặc định (`Width="1200" Height="760"`). Đã thử qua nhiều phương án trước khi chốt bản cuối:

| Phương án | Kết quả |
|---|---|
| Đổi toàn bộ `Grid.RowDefinitions` (root + `TabControl` + `TabItem` "Hàng tiền") từ `*`/`Auto` lẫn lộn sang toàn bộ `Auto`, thêm `MaxHeight` cho `DataGrid`/`TabControl` | ❌ Gây hiệu ứng ngược — control phình lên **đúng bằng `MaxHeight`** thay vì co theo nội dung thật. Gotcha WPF: set `MaxHeight` mà không kèm `Height` cụ thể khiến control có `ScrollViewer`/`ContentPresenter` nội bộ dùng `Stretch` (cả `TabControl` lẫn `DataGrid`) hiểu là "tôi muốn cao tới `MaxHeight`" thay vì "tôi chỉ cần cao bằng nội dung" |
| Thêm `Window.SizeToContent="Height"` | ❌ Xung đột với row `*` trong Grid — khi đo `SizeToContent`, row Star được đo với `availableSize=Infinity` nên tính ra 0, không hoạt động đúng cùng lúc với `*` row |
| **Bản cuối (giữ lại):** revert gần như nguyên bản gốc — root `Grid` Row 3 (`TabControl`) = `Height="*"`; `TabItem` "1. Hàng tiền" Row 0 (`DataGrid`) = `Height="*"`; không `MaxHeight`/`VerticalAlignment="Top"` nào ở cả 2. **Chỉ khác gốc đúng 1 chỗ:** Footer (root Grid Row 5) đổi từ `Height="Auto"` → `Height="100"` cố định | ✅ `DataGrid` co giãn lấp đầy tab, "+ Thêm dòng" luôn nằm sát dưới nó; Footer cố định 100px luôn sát đáy cửa sổ dù resize/maximize cỡ nào — user xác nhận đúng ý muốn |

> Bài học: khi 1 control WPF có `ScrollViewer` nội bộ (DataGrid, TabControl, ScrollViewer trực tiếp...) không set `Height` rõ ràng, tránh chỉ set `MaxHeight` một mình để "giới hạn" — nó có thể khiến control phình tới đúng giá trị `MaxHeight` thay vì co theo nội dung. Muốn giới hạn tăng trưởng mà vẫn co đúng theo nội dung thật, nên bọc trong `ScrollViewer` riêng có `MaxHeight` áp cho chính `ScrollViewer` đó, không áp trực tiếp lên control con.

---

## Edge Cases & Error Handling

| Scenario | Expected Behavior | Handled? |
|----------|------------------|----------|
| BE không chạy | Error banner: "Không thể tải dữ liệu: ..." | ✅ |
| Chưa chọn khách hàng khi Save | `ErrorMessage = "Vui lòng chọn khách hàng."` | ✅ |
| Lines rỗng khi Save | `ErrorMessage = "Vui lòng nhập ít nhất một mặt hàng."` | ✅ |
| Tồn kho không đủ — 1 sản phẩm | MessageBox với message từ BE (1 dòng lỗi) | ✅ |
| Tồn kho không đủ — nhiều sản phẩm | MessageBox với message từ BE (tất cả dòng lỗi gom lại) | ✅ |
| Sản phẩm đã ngưng (BE trả 400) | MessageBox `ex.Message` | ✅ |
| BE trả lỗi 400 với body `{ "error": "..." }` | `EnsureSuccessOrThrowAsync` parse body → `MessageBox.Show(ex.Message)` | ✅ |
| Xóa → BE trả 404 | Error banner trên form | ✅ |
| Cancel khi đang sửa | Reload lại dữ liệu từ API | ✅ |
| List rỗng | `_currentIndex = -1`, form trống | ✅ |
| 401 Unauthorized | `HttpRequestException` → Error banner | ⚠️ Không surface rõ lý do |
| Đóng form khi có dữ liệu chưa lưu | Dialog "Bạn có chắc muốn đóng? Dữ liệu chưa lưu sẽ bị mất." [Có/Không] | ✅ |
| Báo cáo: hủy popup filter (Hủy hoặc [X]) | `ShowDialog() != true` → không điều hướng, không gọi API | ✅ |
| Báo cáo: không filter nào → submit | Trả về toàn bộ dòng, `CurrentFilter.Summary = "Tất cả chứng từ"` | ✅ |
| Báo cáo: không có dòng khớp filter | Empty state "Không có dữ liệu khớp bộ lọc." | ✅ |
| Báo cáo: lỗi khi gọi API | `HasError = true`, error banner hiển thị `ErrorMessage` | ✅ |
| Xuất Excel: người dùng bấm Cancel ở SaveFileDialog | Không làm gì, không throw | ✅ |
| Xuất Excel: lỗi ghi file (đường dẫn không hợp lệ, file đang mở...) | `MessageBox.Show(ex.Message, "Xuất Excel thất bại", Warning)` | ✅ |

---

## Known Issues

| # | Severity | Mô tả | Fix đề xuất |
|---|---|---|---|
| 1 | 🟡 Medium | `OnSelectedCustomerChanged` cast `ISearchableItem` → concrete `Customer` model — layer violation (fragile string-name matching đã fix 2026-07-15 bằng `SaleCareEmployeeId` FK, nhưng cast vẫn còn) | Dùng `value?.Name` từ `ISearchableItem` interface |
| 2 | 🟡 Medium | `LoadAsync2` — tên command khó hiểu | Đổi thành `RefreshCommand` / `RefreshAsync` |
| 3 | 🟡 Medium | Không có confirm dialog trước khi xóa (list view) | Thêm `MessageBox.Show("Bạn có chắc muốn xóa?", ...)` |
| ~~4~~ | ~~🟡 Medium~~ | ~~`EnsureSuccessStatusCode()` không surface BE error body~~ | ✅ **Fixed 2026-06-11** — `EnsureSuccessOrThrowAsync` |
| 5 | 🟡 Medium | `OnContentRendered` gọi `AddNewCommand` mỗi lần mở window | Cân nhắc chỉ gọi khi `_orderListCache` rỗng |
| 6 | 🟢 Low | `SaveAsync` gọi `LoadOrdersAsync` + `NavigateToOrder` — double round-trip | Cache result từ Create/Update response thay vì reload toàn bộ list |
| 7 | 🟠 High | **[OPEN, chưa fix]** `DataGrid` ở tab "1. Hàng tiền" đôi khi không hiện gì (không cả header cột) khi mở `SalesOrderWindow` — chỉ hiện lại sau khi resize/maximize cửa sổ. Xảy ra cả đơn mới lẫn đơn đã có dòng, không crash (`C:\crash_log.txt` trống). Nghi vấn: rendering-tier glitch khi chạy WPF app qua GPU ảo hoá của UTM VM — đã đề xuất test bằng registry `HKCU\SOFTWARE\Microsoft\Avalon.Graphics\DisableHWAcceleration=1` (ép WPF dùng software rendering) nhưng **chưa có kết quả xác nhận** từ user | Chờ user test registry key; nếu xác nhận đúng nguyên nhân → thêm `RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly` vào `App.xaml.cs OnStartup` |

---

## Test Coverage Notes

| Component | Test File | Coverage |
|-----------|-----------|----------|
| `SalesOrderListViewModel` | — | ❌ Missing |
| `SalesOrderViewModel` | — | ❌ Missing |
| `CreateSalesOrderUseCase` (WPF) | — | ❌ Missing |
| `HoldSalesOrderUseCase` (WPF) | — | ❌ Missing |
| `SalesOrderRepository` (WPF) | — | ❌ Missing |
| `SalesOrderLineItem.RecalculateAmount` | — | ❌ Missing |
| `SalesOrderReportViewModel` | — | ❌ Missing |
| `SalesOrderReportFilterViewModel.BuildFilter` | — | ❌ Missing |
| `NavigationService.NavigateTo(string, object)` | — | ❌ Missing |

**Suggested test cases:**
- [ ] Load: BE trả data → `SalesOrders` populated, StatusLabel mapped đúng
- [ ] Load: BE lỗi → `HasError = true`, `ErrorMessage` set
- [ ] Save Create: `SelectedCustomer = null` → `ErrorMessage` hiển thị
- [ ] Save Create: `Lines.Count = 0` → `ErrorMessage` hiển thị
- [ ] EditSalesOrder: confirm dialog → No → form không mở
- [ ] EnsureSuccessOrThrowAsync: 400 với body `{ "error": "Lỗi X" }` → throw Exception("Lỗi X")
- [ ] EnsureSuccessOrThrowAsync: 400 không có body → throw Exception("Lỗi 400")
- [ ] `SalesOrderLineItem`: `Quantity = 3`, `UnitPrice = 100000`, `DiscountRate = 0` → `Amount = 300000`
- [ ] `SalesOrderLineItem`: `Quantity = 2`, `UnitPrice = 150000`, `DiscountRate = 10` → `Amount = 270000`
- [ ] `RecalculateTotals`: 2 lines với CK khác nhau → `TotalPayment = TotalAmount − TotalDiscount`
- [ ] `OpenReport`: popup Hủy → không gọi `NavigateTo`
- [ ] `OpenReport`: popup Submit → `NavigateTo` gọi với đúng `SalesOrderReportFilter` từ `BuildFilter()`
- [ ] `NavigateTo(viewName, parameter)`: `CurrentContent.DataContext` implement `INavigationParameterAware` → `OnNavigatedTo` được gọi với đúng parameter
- [ ] `SalesOrderReportViewModel.LoadAsync`: API trả rỗng → `HasLines = false`, totals = 0

---

## DI Registration (`HomeServiceCollectionExtensions.cs`)

```csharp
// ── Sales: Views + ViewModels ────────────────────────────────────────────
services.AddTransient<SalesOrderListView>();
services.AddTransient<SalesOrderListViewModel>();
services.AddTransient<SalesOrderWindow>();
services.AddTransient<SalesOrderViewModel>();
services.AddTransient<SalesOrderPrintWindow>();
services.AddTransient<SalesOrderReportFilterWindow>();
services.AddTransient<SalesOrderReportFilterViewModel>();
services.AddTransient<SalesOrderReportView>();
services.AddTransient<SalesOrderReportViewModel>();

// ── Sales: UseCases ──────────────────────────────────────────────────────
services.AddTransient<IGetSalesOrdersUseCase, GetSalesOrdersUseCase>();
services.AddTransient<IGetNextSalesOrderCodeUseCase, GetNextSalesOrderCodeUseCase>();
services.AddTransient<ICreateSalesOrderUseCase, CreateSalesOrderUseCase>();
services.AddTransient<IUpdateSalesOrderUseCase, UpdateSalesOrderUseCase>();
services.AddTransient<IDeleteSalesOrderUseCase, DeleteSalesOrderUseCase>();
services.AddTransient<IHoldSalesOrderUseCase, HoldSalesOrderUseCase>();
services.AddTransient<IGetSalesOrderReportUseCase, GetSalesOrderReportUseCase>();

// ── Sales: Repository ────────────────────────────────────────────────────
services.AddTransient<ISalesOrderRepository, SalesOrderRepository>();

// ── Sales: Service + typed HttpClient ────────────────────────────────────
services.AddHttpClient<ISalesOrderService, SalesOrderService>(client =>
{
    client.BaseAddress = new Uri(serverUrl);
    client.Timeout     = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

// ── Sales: Window factory ────────────────────────────────────────────────
services.AddTransient<Func<SalesOrderWindow>>(sp => () => sp.GetRequiredService<SalesOrderWindow>());
services.AddTransient<Func<SalesOrderPrintWindow>>(sp => () => sp.GetRequiredService<SalesOrderPrintWindow>());
services.AddTransient<Func<SalesOrderReportFilterWindow>>(sp => () => sp.GetRequiredService<SalesOrderReportFilterWindow>());
```

---

## Notes

- WPF không có `GetSalesOrderByIdUseCase` — dùng list cache + navigation (Prev/Next)
- `SalesOrderListItem` là immutable (`init`-only properties) — khi Hold/Confirm, tạo item mới từ DTO rồi thay thế trong `_allItems`
- `SalesOrderLineItem` dùng `INotifyPropertyChanged` thủ công (không dùng CommunityToolkit) để hỗ trợ `RecalculateAmount` side-effect
- Lookup data (Customers, Employees, Products) được load khi mở window, không reload khi navigate
- `LoadLookupsAsync` dùng `Task.WhenAll` để load 3 lookups song song
- `_nextDocumentNumber` được cache từ `GetNextSalesOrderCodeUseCase.ExecuteAsync()` khi init
- `NavigationRoutes.SalesOrders.Report = "SalesOrderReportView"` — route mới (2026-07-16), là feature đầu tiên thực sự dùng `NavigateTo(viewName, parameter)` với parameter khác `null`
- `ClosedXML` (2026-07-16) là dependency Excel **mới thêm vào WPF client** — trước đây chỉ BE dùng để đọc import Excel khách hàng; giờ WPF cũng ghi file `.xlsx` trực tiếp từ máy client, không qua BE
- `SalesOrderReportFilterWindow` không dùng lại `Func<T>` factory pattern để trả kết quả — thay vào đó gọi trực tiếp `window.BuildFilter()` sau khi `ShowDialog() == true`, đơn giản hơn so với việc thêm 1 event/callback riêng

---

*Generated by `/ct-ai-document` on 2026-05-01*
*Updated 2026-05-01: thêm DiscountRate/TotalDiscount/TotalPayment, đổi prefix BH → BC, footer 3 cột ngang*
*Updated 2026-05-23: thêm `IGetNextSalesOrderCodeUseCase`, refactor `GenerateNextDocumentNumber` → API call, parallel `Task.WhenAll` lookups, cập nhật DI*
*Updated 2026-06-11: auto-select NV bán hàng theo `Customer.SaleCare`; dirty tracking + confirm dialog khi đóng form; fix `async void OnContentRendered`; EnsureSuccessOrThrowAsync (parse BE error body); MessageBox alert khi ghi sổ lỗi; confirm dialog trước khi sửa; SalesOrderStatus enum (Normal/Held/Confirmed); IHoldSalesOrderUseCase + IConfirmSalesOrderUseCase; Status column + Hold/Confirm toolbar buttons; cập nhật DI*
*Updated 2026-07-15: thêm `SalesOrderPrintWindow` (preview + in hóa đơn bán hàng) tự động mở sau khi Ghi sổ thành công; VAT 8% hằng số chỉ tính khi in; cập nhật DI*
*Updated 2026-07-15 (fix thuế): fix bug thuế sản phẩm bị bỏ qua khi ghi sổ — `SalesOrderLineItem` thêm `TaxRate`/`TaxAmount` (auto-fill từ `Product.VatRate` qua `SalesOrderTaxCalculator`), footer thêm `TotalTaxAmount`/`GrandTotal`, DataGrid thêm cột "Thuế suất"/"Tiền thuế"; `SalesOrderPrintWindow` bỏ hằng số 8% cũ, dùng `line.TaxRate`/`order.GrandTotal` thật từ BE*
*Updated 2026-07-15: ô "Khách hàng" tìm thêm theo số điện thoại — thêm `Phone` (default `null`) vào `ISearchableItem` (`Shared/Controls/ISearchableItem.cs`), sửa `AppSearchableComboBox.PopulateFiltered` match thêm `Phone`; áp dụng tự động cho mọi window dùng control này (Customer, Receipt, Payment, SalesOrder, SalesReturn, Warehouse) vì `Customer`/`Employee`/`Supplier` đã có sẵn field `Phone`, `Product`/`WarehouseProductItem` giữ nguyên hành vi cũ (Phone = null, không match)*
*Updated 2026-07-15 (dropdown hiện SĐT): thêm `ISearchableItem.DropdownText` (default interface member, "Mã — Tên — SĐT" nếu có Phone) — riêng cái này KHÔNG dùng `DisplayMemberPath` được vì WPF resolve property qua reflection trên runtime type, không thấy default interface implementation; thay vào đó `AppSearchableComboBox.xaml` dùng `ListBox.ItemTemplate` + `SearchableItemDropdownTextConverter` (converter gọi qua interface reference bằng C# thuần) để hiển thị đúng. `DisplayText`/`SearchBox.Text` sau khi chọn không đổi*
*Updated 2026-07-16 (bỏ status Confirmed): BE xoá hoàn toàn status "Confirmed" (2) và endpoint `PUT /{id}/confirm`; đơn mới tạo mặc định status `0` (Normal, do BE quyết định) thay vì `1` (Held) trước đây. WPF: `StatusLabel` chỉ còn `"📄 Ghi sổ"` (0, mặc định) / `"⏸ Treo"` (1) — bỏ nhánh `2 => "✅ Xác nhận"` trong `SalesOrderListItem.FromDto` và `SalesOrderViewModel.OnCurrentOrderChanged`; xoá `ConfirmOrderCommand`/`ConfirmOrderAsync` (`SalesOrderViewModel`) và `ConfirmSalesOrderCommand`/`ConfirmSalesOrderAsync` (`SalesOrderListViewModel`) cùng 2 nút "✅ Xác nhận" trong `SalesOrderWindow.xaml`/`SalesOrderListView.xaml`; xoá toàn bộ chain `IConfirmSalesOrderUseCase`/`ConfirmSalesOrderUseCase`, `ISalesOrderRepository.ConfirmAsync`/`SalesOrderRepository.ConfirmAsync`, `ISalesOrderService.ConfirmAsync`/`SalesOrderService.ConfirmAsync`, và DI registration trong `HomeServiceCollectionExtensions.cs`; `HoldSalesOrderAsync`/`HoldAsync` bỏ luôn check `Status == 2` (dead code vì Confirmed không còn tồn tại). `HoldSalesOrderCommand`/`PUT /{id}/hold` giữ nguyên, không đổi.*
*Updated 2026-07-16 (Báo cáo bán hàng): thêm nút "📊 Báo cáo" trên `SalesOrderListView` → popup filter (`SalesOrderReportFilterWindow`: Mặt hàng/Nhân viên/Khách hàng/Từ-Đến ngày, tất cả optional) → điều hướng sang trang riêng `SalesOrderReportView` (DataGrid dòng chi tiết + totals footer + In/Xuất Excel). Thêm mới: `SalesOrderReportFilter`, `SalesOrderReportLineItem`, `SalesOrderReportLineDto`, `IGetSalesOrderReportUseCase`/`GetSalesOrderReportUseCase`, `SalesOrderReportFilterViewModel`, `SalesOrderReportViewModel`, `SalesOrderReportFilterWindow`, `SalesOrderReportView`; `ISalesOrderService`/`SalesOrderService`/`ISalesOrderRepository`/`SalesOrderRepository` thêm `GetReportAsync`. Fix kiến trúc quan trọng: `NavigationService.NavigateTo(string, object parameter)` trước đây là stub bỏ qua parameter — đã hiện thực hoá thật qua interface mới `Core/Navigation/INavigationParameterAware`, đây là feature đầu tiên dùng navigation có tham số; thêm route `NavigationRoutes.SalesOrders.Report`. Thêm dependency mới **ClosedXML 0.105.0** vào `DesktopLamour.csproj` để WPF client tự xuất file Excel (trước đây chỉ BE dùng ClosedXML để đọc import). Sửa 1 bug layout: dòng tổng trong bảng in (`FlowDocument`) bị lệch cột do thiếu 1 cell rỗng sau ô gộp span-4 — đã fix trước khi merge. Cập nhật DI trong `HomeServiceCollectionExtensions.cs`. Cả BE lẫn WPF build 0 lỗi.*
*Updated 2026-07-18 (redesign bộ lọc báo cáo theo UI tham chiếu): `SalesOrderReportFilterWindow` mở rộng — thêm "Kỳ báo cáo" preset dropdown (`SalesOrderReportPeriods`, mặc định "Đầu tháng đến hiện tại", tự động điền Từ/Đến qua `ApplyPeriodPreset`), "Đơn vị tính"/"Nhóm VTHH" dropdown (distinct values từ `Product.Unit`/`Product.Category` đã load sẵn qua `IGetProductsUseCase`, không cần API mới — chọn "Tất cả" = không lọc), đổi ô "Mặt hàng" từ `AppSearchableComboBox` single-select sang `DataGrid` checklist multi-select (`ProductCheckItem`) + "Chọn tất cả", nút "Xóa điều kiện" reset toàn bộ filter. `SalesOrderReportFilter` đổi `ProductId`/`ProductLabel` (single) → `ProductIds`/`ProductLabels` (list), thêm `Unit`/`Category`. Đồng bộ contract với BE: `ISalesOrderService`/`SalesOrderRepository`/`IGetSalesOrderReportUseCase.GetReportAsync`/`ExecuteAsync` đổi `productId` (int?) → `productIds` (IEnumerable<int>?, gửi query string bằng nhiều key lặp `product_ids=`), thêm `unit`/`category` (qua `Uri.EscapeDataString`). `SalesOrderReportLineDto`/`SalesOrderReportLineItem` thêm `Unit`/`Category`; `SalesOrderReportView` DataGrid + `SalesOrderReportViewModel` Print (`FlowDocument`)/Xuất Excel (`ClosedXML`) thêm 2 cột "ĐVT"/"Nhóm VTHH". Thêm mới: `Domain/Models/ProductCheckItem.cs`, `Domain/Models/SalesOrderReportPeriods.cs`. Cả BE lẫn WPF build 0 lỗi.*
*Updated 2026-07-18 (di chuyển vị trí nút Báo cáo): theo yêu cầu, chuyển `OpenReportCommand` (+ `Func<SalesOrderReportFilterWindow>` factory) từ `SalesOrderListViewModel`/toolbar `SalesOrderListView` (bên trong "Chứng từ bán hàng") lên `SalesViewModel`/`SalesView` — tile "📊 Báo cáo" thứ 3 trên màn hình menu "Bán hàng" cấp cha, ngang hàng "Chứng từ bán hàng"/"Hàng bán bị trả lại". Không cần đăng ký DI mới (factory đã có sẵn). WPF build 0 lỗi.*
*Updated 2026-07-18 (7 kiểu "Thống kê theo" + group/subtotal): "Thống kê theo" đổi từ dropdown fixed "Mặt hàng" sang 7 kiểu thật — `SalesOrderReportTypes` (Mặt hàng, Mặt hàng & khách hàng, Mặt hàng & nhân viên, Khách hàng, Nhân viên, Khách hàng & nhân viên, Khách hàng & mặt hàng). Xác nhận với user trước khi build: (1) type đổi CÁCH HIỂN THỊ — group + subtotal — không đổi filter hay gọi API khác; (2) type 2 vế nest theo đúng thứ tự nhãn (vế đầu = group ngoài, vế sau = subgroup trong); (3) mọi filter luôn hiển thị/dùng được bất kể type; (4) Print/Excel giữ nguyên phẳng, không group (deferred). Thêm `SalesOrderReportFilter.ReportType` (truyền qua navigation parameter); `SalesOrderReportFilterViewModel.SelectedReportType`/`ReportTypes`. `SalesOrderReportViewModel` thêm `DisplayRows` (`ObservableCollection<ReportDisplayRow>`), `RebuildDisplayRows`/`AppendGroup` (đệ quy group 1-2 cấp qua `GroupingsByType`, `OrderBy` case-insensitive theo group key, subtotal = `Sum` Quantity/Amount/TaxAmount/GrandTotal của group). `SalesOrderReportView` DataGrid đổi `ItemsSource` từ `Lines` → `DisplayRows` (property names giống hệt `SalesOrderReportLineItem` nên cột XAML không đổi), thêm `RowStyle` bold + tô nền cho dòng `IsSubtotal`. Thêm mới: `Domain/Models/SalesOrderReportTypes.cs`, `Domain/Models/ReportDisplayRow.cs`. Không có BE change nào (dữ liệu vẫn cùng 1 danh sách dòng phẳng đã có sẵn product/customer/employee, group hoàn toàn client-side). WPF build 0 lỗi.*
*Updated 2026-07-18 (báo cáo đổi sang bảng TỔNG HỢP kiểu MISA, thay thế màn hình chi tiết): theo yêu cầu thiết kế lại `SalesOrderReportView` theo ảnh tham chiếu "TỔNG HỢP BÁN HÀNG THEO MẶT HÀNG" — mỗi hàng giờ là 1 nhóm CỘNG DỒN cả kỳ (Mã hàng/Tên hàng/ĐVT/Khách hàng/Nhân viên + Số lượng bán/Doanh số bán/Chiết khấu/SL trả lại/GT trả lại/GT giảm giá/Doanh thu thuần), không còn liệt kê từng dòng chứng từ riêng lẻ. Xác nhận với user trước khi build: (1) màn hình mới thế chỗ hoàn toàn (không giữ song song 2 kiểu); (2) SL/GT trả lại nối THẬT với module "Hàng bán bị trả lại" (không phải placeholder 0); (3) bỏ tính năng kéo-thả cột để nhóm động (quá phức tạp cho WPF DataGrid thường); (4) toolbar chỉ giữ In/Xuất khẩu/Đóng hoạt động thật. Gọi endpoint BE mới `GET /api/v1/sales-orders/summary-report` → `IGetSalesOrderSummaryReportUseCase`/`GetSalesOrderSummaryReportUseCase` (thin pass-through) → `ISalesOrderRepository.GetSummaryReportAsync` (đổi contract giống `GetReportAsync`) → `ISalesOrderService.GetSummaryReportAsync` (build query string y hệt pattern `GetReportAsync`, `productIds` nhiều key lặp, `unit`/`category` qua `Uri.EscapeDataString`). `SalesOrderReportViewModel` viết lại: `Items` (`SalesOrderSummaryLineItem`, finest-grain triple từ BE) thay cho `Lines`; `RebuildDisplayRows`/`AppendGroup` giữ đệ quy 1-2 cấp qua `GroupingsByType` (mỗi entry gắn thêm `SummaryDimension` Product/Customer/Employee) nhưng giờ AGGREGATE toàn bộ items ở cấp lá thành 1 dòng duy nhất thay vì liệt kê raw; subtotal chỉ thêm ở cấp KHÔNG PHẢI cấp lá (tránh dòng trùng lặp vô nghĩa vì cấp lá vốn đã là 1 dòng). Thêm `ChooseParametersCommand` mở lại `SalesOrderReportFilterWindow` ngay tại trang báo cáo (khớp nút "Chọn tham số..." trong ảnh) — không cần quay lại menu Bán hàng. `PrintCommand`/`ExportExcelCommand` viết lại theo cột mới, xuất `DisplayRows` (bảng tổng hợp) thay vì `Lines` phẳng. Thêm mới: `Domain/Models/SalesOrderSummaryLineItem.cs`, `Data/Services/Dtos/SalesOrderSummaryLineDto.cs`, `Domain/UseCases/IGetSalesOrderSummaryReportUseCase.cs`/`GetSalesOrderSummaryReportUseCase.cs`; `ReportDisplayRow.cs` đổi shape hoàn toàn (bỏ field per-document, thêm field tổng hợp + `SummaryDimension` enum). DI: thêm `IGetSalesOrderSummaryReportUseCase` trong `HomeServiceCollectionExtensions.cs`. Endpoint `/report` (chi tiết) cũ + `IGetSalesOrderReportUseCase`/`SalesOrderReportLineItem` liên quan giữ nguyên trong code, KHÔNG bị xóa, nhưng không còn được gọi từ màn hình báo cáo. Known gaps (đã note với user, không block): "Giá trị giảm giá" luôn = 0 (khái niệm không tồn tại trong domain); sản phẩm/KH/NV không có hoạt động trong kỳ sẽ không xuất hiện (khác ảnh tham chiếu vốn liệt kê cả SL=0). Cả BE lẫn WPF build 0 lỗi.*
*Updated 2026-07-18 (fix scroll + cột "Tên hàng" bị bóp hẹp): với cột `Width="*"` cùng nhiều cột fixed-width khác, WPF `DataGrid` ưu tiên co giãn cột star để vừa khít viewport thay vì hiện thanh cuộn ngang — khiến "Tên hàng" có thể bị bóp còn vài pixel trên màn hình hẹp thay vì cuộn. Fix: thêm `MinWidth="220"` cho cột "Tên hàng" (ép DataGrid tràn ngang khi không đủ chỗ thay vì bóp nhỏ) + khai báo tường minh `ScrollViewer.HorizontalScrollBarVisibility`/`VerticalScrollBarVisibility="Auto"` trên `ReportGrid` (`SalesOrderReportView.xaml`).*
*Updated 2026-07-18 (nhóm 2 vế đổi sang DataGrid grouping thật kiểu MISA, theo ảnh tham chiếu): trước đó type 2 vế (vd "Mặt hàng & khách hàng") hiển thị bằng cách chèn "dòng subtotal" thủ công xen giữa các dòng dữ liệu trong CÙNG 1 danh sách phẳng — không giống ảnh tham chiếu (dòng nhóm là 1 THANH TIÊU ĐỀ tô màu riêng "Tên hàng : {giá trị} (N)", các dòng con bên dưới chỉ hiện Mã/Tên khách hàng, KHÔNG lặp lại tên sản phẩm). Đổi sang dùng **DataGrid grouping native của WPF** (`ICollectionView.GroupDescriptions`) thay vì tự chèn dòng subtotal:
  - `ReportDisplayRow` bỏ `IsSubtotal`/`IndentLevel`/`Subtotal()`; thêm `GroupKey`/`GroupLabel` (set trên leaf row khi type có 2 dimension, dùng làm group key cho `PropertyGroupDescription`); thêm `IsGroupHeader` (chỉ dùng cho export, không dùng khi hiển thị on-screen vì WPF tự vẽ header nhóm).
  - `SalesOrderReportViewModel.RebuildDisplayRows` viết lại: leaf row giờ LUÔN LÀ 1 dòng cộng dồn đầy đủ (không còn phân biệt "raw line" vs "subtotal") — group theo TOÀN BỘ dimension đang active (1 hoặc 2 vế) thành 1 dòng duy nhất mỗi tổ hợp; field nào KHÔNG PHẢI dimension trong cùng (inner) thì để trống (vd type "Mặt hàng & khách hàng": Mã/Tên hàng để trống ở dòng con vì đã hiện ở header nhóm, chỉ Mã/Tên khách hàng hiện; ĐVT vẫn hiện vì Product có mặt trong dimension dù là outer). `DisplayRows` (ObservableCollection phẳng, đã sort sẵn) được bọc bởi `RowsView` (`ListCollectionView` qua `CollectionViewSource.GetDefaultView`), thêm `PropertyGroupDescription(GroupKey)` khi type 2 vế.
  - `SalesOrderReportView.xaml`: `ItemsSource` đổi từ `DisplayRows` → `RowsView`; thêm `HeadersVisibility="Column"` (bỏ cột row-header để căn cột khớp header nhóm tốt hơn — không hoàn hảo 100% vì cột `Tên hàng` là star-width, MISA dùng grid engine riêng nên căn cột chuẩn tuyệt đối, WPF DataGrid thường thì không); thêm `DataGrid.GroupStyle` với `HeaderTemplate` custom — 1 `Border` tô màu brand, hiển thị nhãn "{GroupLabel} : {GroupKey} ({count})" (in đậm) + 7 cột số liệu cộng dồn cho cả nhóm.
  - 2 converter mới (`Shared/Converters/`): `GroupHeaderTextConverter` (build chuỗi nhãn từ `Items` của `CollectionViewGroup`, lấy `GroupLabel`/`GroupKey` từ item đầu tiên + `Count`), `GroupSumConverter` (nhận `Items` + `ConverterParameter` tên field → tính tổng qua LINQ `Sum`, trả chuỗi định dạng `N0`/số nguyên tuỳ field) — đăng ký trong `Shared/AppConverters.xaml`.
  - Print (`FlowDocument`)/Xuất Excel (`ClosedXML`) được nâng cấp theo — thêm `BuildExportRows()` chèn 1 dòng header nhóm (in đậm, có tổng) trước mỗi nhóm mới khi phát hiện `GroupKey` đổi giữa 2 dòng liên tiếp trong `DisplayRows` (đã sort sẵn nên các dòng cùng nhóm luôn liền kề) — closes gap trước đó ("Print/Excel giữ nguyên phẳng, không group") cho type 2 vế, không tốn thêm kiến trúc mới vì tái dùng đúng `GroupKey`/`GroupLabel` đã có.
  - Known limitation (không block, đã cân nhắc trade-off do thời gian): không có nút thu gọn/mở rộng (expand/collapse) nhóm như icon "-" trong ảnh MISA — WPF `GroupStyle` mặc định không hỗ trợ toggle mà cần `GroupStyle.ContainerStyle` custom riêng (Expander control), việc này bị hoãn lại vì tăng đáng kể độ phức tạp so với lợi ích, có thể làm thêm nếu user yêu cầu. Căn cột giữa header nhóm và cột dữ liệu bên dưới cũng chỉ là ước lượng (khớp width cứng theo từng cột số liệu), không tự động đồng bộ 100% với cột `Tên hàng` (star-width).*
*Updated 2026-07-18 (fix bug: type 2 vế chỉ hiện 1 dòng, không có group header, "Số dòng = 0"): bản đầu tiên của grouping-native (commit ở trên) bị lỗi — `RebuildDisplayRows` mutate TRỰC TIẾP `DisplayRows` (ObservableCollection) BÊN TRONG khối `_rowsView.DeferRefresh()` cùng lúc với việc set `GroupDescriptions`/`SortDescriptions`. `DeferRefresh()` chỉ nhằm gộp các thay đổi CẤU HÌNH của view (Group/Sort/Filter descriptions) thành 1 lần refresh — không nhằm để mutate SOURCE COLLECTION bên trong nó; làm vậy khiến `ListCollectionView` xử lý các sự kiện `CollectionChanged` (Clear/Add) theo cấu hình group/sort CŨ (chưa áp dụng cấu hình mới vì đang bị defer), dẫn tới state nội bộ hỏng — chỉ 1 dòng còn sót lại trên UI, `RowCount` (đọc trực tiếp từ code, không qua view) lại đúng nhưng KHÔNG khớp những gì hiển thị vì bug xảy ra ở tầng view, không phải tầng data.
  - Fix triệt để: bỏ hẳn cách "mutate 1 `ObservableCollection` + `ListCollectionView` dùng chung, sống xuyên suốt qua nhiều lần rebuild". Đổi sang: mỗi lần `RebuildDisplayRows` chạy, build 1 `List<ReportDisplayRow>` MỚI (`_displayRows`, field thường không phải ObservableCollection — không còn ai bind trực tiếp vào nó), rồi tạo 1 `ListCollectionView` HOÀN TOÀN MỚI bọc quanh list đó với `GroupDescriptions`/`SortDescriptions` được set NGAY LÚC TẠO (không cần `DeferRefresh` vì view chưa bind vào UI nên không có gì để defer) — gán `RowsView` (giờ là `[ObservableProperty]`) sang instance mới này. WPF `DataGrid.ItemsSource` tự động rebind sạch sẽ khi property đổi sang view instance khác, tránh hoàn toàn nhóm bug liên quan tới mutating-while-deferred.
  - `BuildExportRows()` đổi sang đọc `_displayRows` (field) thay vì property `DisplayRows` cũ (đã xóa).*
*Updated 2026-07-18 (fix cột bị bóp — đổi toàn bộ Width sang Auto): 11/12 cột đang đặt `Width` cố định bằng pixel (90/70/140/130/100/120/110/90/110/120/130) — khi tổng width vượt quá viewport, WPF ép các cột co lại khiến tiêu đề bị cắt còn 1 ký tự ("Mã hàng"→"M", "Nhân viên"→"N", "SL trả lại"→"Sl"...). Đổi toàn bộ `Width` sang `Auto` (WPF tự đo theo nội dung + tiêu đề, lấy giá trị lớn hơn) — hết cảnh cắt chữ, cột "Tên hàng" giữ `MinWidth="220"` làm sàn. Trade-off: `GroupStyle.HeaderTemplate` (thanh tiêu đề nhóm) vẫn dùng width cứng cho các cột số liệu để căn tạm với header thật — giờ càng khó khớp chính xác 100% vì cột dữ liệu bên dưới co giãn theo nội dung (Auto), không còn cố định; chưa xử lý (cùng nhóm known limitation về căn cột đã note ở trên).*
*Updated 2026-07-18 (fix header vẫn bị cắt dù đã Auto — thêm MinWidth sàn cho từng cột): `Width="Auto"` một mình vẫn bị cắt nhẹ vài ký tự ở header (lý do nghi ngờ: WPF chừa thêm khoảng cho icon sort trong đo đạc auto-width nhưng không cộng dồn đủ). Fix chắc chắn hơn: thêm `MinWidth` làm sàn cho toàn bộ 11 cột còn lại (Mã hàng=95, ĐVT=65, Khách hàng=150, Nhân viên=115, Số lượng bán=115, Doanh số bán=125, Chiết khấu=115, SL trả lại=100, Giá trị trả lại=125, Giá trị giảm giá=140, Doanh thu thuần=150) — `Auto` vẫn được phép giãn thêm nếu nội dung dài hơn sàn, nhưng không bao giờ nhỏ hơn. Đồng thời cập nhật width cột trong `GroupStyle.HeaderTemplate` khớp theo các MinWidth mới này.*
*Updated 2026-07-18 (thêm collapse/expand cho nhóm — đóng known limitation đã note trước đó): đổi `GroupStyle.HeaderTemplate` (chỉ style nội dung header, không kiểm soát được việc ẩn/hiện `ItemsPresenter`) sang `GroupStyle.ContainerStyle` với `ControlTemplate` custom cho `GroupItem`, gốc là 1 `Expander` (`IsExpanded="True"` mặc định) — nội dung header cũ (Border/Grid + `GroupHeaderTextConverter`/`GroupSumConverter`) chuyển nguyên vẹn vào `Expander.Header` (DataContext vẫn là `CollectionViewGroup` như trước, binding không đổi); `Expander.Content` = `<ItemsPresenter/>` (danh sách dòng con — khách hàng). Mỗi `GroupItem` là 1 `Expander` instance riêng nên tự quản lý trạng thái expand/collapse độc lập, không cần thêm property nào trên ViewModel. Dùng `Expander` mặc định của WPF (chưa có style `AppExpander` riêng trong design system) — chevron toggle mặc định của hệ điều hành thay cho icon "−" trong ảnh MISA, cùng chức năng collapse/expand nhưng khác hình dạng icon.*
*Updated 2026-07-18 (dòng con hiện tên ở CỘT "Tên hàng", canh trái dưới tên nhóm, thay vì cột "Khách hàng"/"Nhân viên" riêng): trước đó với type 2 vế, dòng con (leaf) hiện tên dimension trong (vd Khách hàng) ở CỘT RIÊNG "Khách hàng" — nằm lệch phải so với chữ "Tên hàng" trong thanh tiêu đề nhóm (thanh tiêu đề dùng 1 cột `*` rộng gộp chung, còn dòng dữ liệu tách thành nhiều cột Mã hàng/Tên hàng/ĐVT/Khách hàng/Nhân viên riêng biệt). Đổi sang: dòng con luôn hiện tên dimension TRONG (dù là Khách hàng hay Nhân viên) ngay tại CỘT "Tên hàng" (thụt lề 20px), cột "Khách hàng"/"Nhân viên" để trống cho dòng con (không còn dùng — thông tin đã hiện ở cột Tên hàng) — khớp đúng layout user yêu cầu: "Centella / (thụt lề) Phương Hoa Spa" đọc dọc trong cùng 1 cột.
  - `ReportDisplayRow.Aggregate` viết lại: thêm tham số `isNested` (= `dimensions.Length == 2`) + `innerField` (thay vì 3 bool `showProduct/showCustomer/showEmployee` riêng) — khi `isNested`, tên dimension trong (Product/Customer/Employee tuỳ `innerField`) LUÔN gán vào `ProductName`, `CustomerName`/`EmployeeName` luôn để trống; khi KHÔNG nested (1 vế), giữ nguyên hành vi cũ (mỗi field hiện đúng cột tự nhiên của nó).
  - Thêm `ReportDisplayRow.IsNested` (bool) đánh dấu dòng con của type 2 vế. Bản đầu có thụt lề 20px cho dòng con qua `DataTrigger` trong `ElementStyle` cột "Tên hàng" — theo yêu cầu user đã BỎ thụt lề (không cần margin, canh trái y hệt tên nhóm phía trên). `IsNested` vẫn giữ trên model (không dùng để style nữa, nhưng vẫn đúng ngữ nghĩa nếu cần sau này).*
*Updated 2026-07-18 (cột ẩn/hiện động theo Thống kê theo + fix width Auto gây "nhảy" dữ liệu khi collapse): 3 vấn đề user báo cùng lúc — (1) cột "Tên hàng" nên bỏ, dùng cột "Khách hàng" có sẵn để hiện tên khách hàng; (2) khi filter "Mặt hàng & khách hàng" thì cột "Nhân viên" nên ẩn (luôn trống, không liên quan); (3) khi collapse/expand nhóm, dữ liệu các cột "nhảy" lung tung. Nguyên nhân gốc của cả 3: version trước dùng 1 bộ cột TĨNH (Mã hàng/Tên hàng/ĐVT/Khách hàng/Nhân viên luôn hiện) + "hack" nhét tên dimension trong (dù là Khách hàng hay Nhân viên) vào chung cột "Tên hàng" — vừa gây nhầm lẫn (cột ghi "Tên hàng" nhưng hiện tên khách hàng), vừa không ẩn được cột thật sự không liên quan; đồng thời `Width="Auto"` khiến WPF tính lại độ rộng cột dựa trên các dòng ĐANG HIỂN THỊ — khi collapse/expand làm thay đổi tập dòng visible, độ rộng cột tính lại khác đi → nhảy hình.
  - Fix (1)+(2) — cột ẩn/hiện ĐỘNG theo `ReportType`: bỏ hẳn cơ chế "nhét chung vào Tên hàng" (`ReportDisplayRow.Aggregate` quay lại nhận `showProduct/showUnit/showCustomer/showEmployee` như bản gốc — mỗi dimension về đúng cột tự nhiên của nó, KHÔNG còn tham số `isNested`/`innerField`, bỏ hẳn `IsNested`). Thêm 4 property mới trên `SalesOrderReportViewModel`: `IsProductColumnsVisible` (= dimension trong cùng là Product — tức Product KHÔNG phải dimension NGOÀI/header), `IsUnitColumnVisible` (= Product có mặt bất kỳ đâu trong dimension đang chọn), `IsCustomerColumnVisible`/`IsEmployeeColumnVisible` (tương tự, theo dimension trong cùng) — tính lại mỗi lần `RebuildDisplayRows` chạy. XAML: mỗi `DataGridColumn` (Mã hàng/Tên hàng/ĐVT/Khách hàng/Nhân viên) bind `Visibility` qua `{Binding DataContext.IsXxxVisible, ElementName=ReportGrid, Converter={StaticResource BoolToVisibilityConverter}}` — dùng `ElementName` (không phải `RelativeSource AncestorType`) vì `DataGridColumn` không nằm trong visual tree, `RelativeSource` không truy ngược lên được, còn `ElementName` tra theo NameScope của trang nên vẫn hoạt động bình thường dù target không có ancestor. Với type "Mặt hàng & khách hàng": Product là dimension NGOÀI (hiện ở group header) → ẩn Mã hàng/Tên hàng; Employee không active → ẩn Nhân viên; chỉ còn ĐVT (Product active) + Khách hàng (dimension trong) + 7 cột số liệu hiện.
  - Fix (3) — quay lại `Width` cố định bằng pixel (Mã hàng=95, Tên hàng=220, ĐVT=65, Khách hàng=150, Nhân viên=115, Số lượng bán=115, Doanh số bán=125, Chiết khấu=115, SL trả lại=100, Giá trị trả lại=125, Giá trị giảm giá=140, Doanh thu thuần=150 — đúng các số đã dùng làm `MinWidth` trước đó) thay cho `Width="Auto"` — độ rộng cột giờ ổn định, không phụ thuộc dòng nào đang render nên không còn "nhảy" khi collapse/expand. Trade-off đã chấp nhận trước đó (căn cột thanh tiêu đề nhóm chỉ là ước lượng) giờ CHÍNH XÁC HƠN vì cả 2 bên (header Grid + DataGridColumn) đều dùng width cố định giống nhau.
  - Known gap (chưa xử lý, không thuộc phạm vi lần này): Print/Excel vẫn xuất đủ cả 5 cột định danh (Mã hàng/Tên hàng/ĐVT/Khách hàng/Nhân viên) bất kể `IsXxxColumnVisible` — cột không liên quan sẽ ra ô trống trong file xuất, không ẩn cột như trên màn hình.*
*Updated 2026-07-18 (SỬA LẠI — bản trên hiểu sai yêu cầu, quay về đúng thiết kế merged-identity): sau khi làm bản "cột Khách hàng/Nhân viên ẩn/hiện động" ở trên, user chỉ ra bản đó ĐÃ LÀM MẤT layout đúng mà họ muốn (tên khách hàng nằm dưới tên sản phẩm, canh trái CÙNG 1 CỘT, không tách riêng) — tức yêu cầu trước đó "Remove cột tên hàng, thay bằng cột khách hàng" đã bị hiểu sai thành "xoá/ẩn cột Tên hàng, dùng cột Khách hàng CÓ SẴN riêng biệt" thay vì đúng ý "gộp chung 1 cột nhận diện (không cần 2 cột tách biệt)". Sửa lại triệt để lần này — bỏ HẲN khái niệm "cột Khách hàng"/"cột Nhân viên" ra khỏi bảng (không còn ẩn/hiện động nữa vì không cần tồn tại):
  - `ReportDisplayRow` bỏ hẳn field `CustomerName`/`EmployeeName` — chỉ còn `ProductCode`/`ProductName` (dùng làm cột "Mã hàng"/"Tên hàng" DUY NHẤT, luôn hiện danh tính CHÍNH của dòng đó dù là sản phẩm/khách hàng/nhân viên).
  - `Aggregate(items, identityField, showUnit)` — tham số `identityField` (không còn 3 bool `showProduct/showCustomer/showEmployee` + không còn nhánh `isNested` riêng) — map trực tiếp `ProductCode`/`ProductName` sang `(Product/Customer/Employee)Code`/`Name` tương ứng tuỳ `identityField` (luôn = `dimensions[^1].Field`, tức dimension TRONG CÙNG — với type 1 vế thì đó cũng chính là dimension duy nhất, không đổi hành vi cũ).
  - Bỏ 2 property `IsCustomerColumnVisible`/`IsEmployeeColumnVisible` trên ViewModel và code-behind (không còn cột để ẩn/hiện) — chỉ giữ `IsUnitColumnVisible` (cột ĐVT, vẫn cần ẩn khi Product không liên quan tới type đang chọn).
  - Xoá 2 `DataGridTextColumn` "Khách hàng"/"Nhân viên" khỏi `SalesOrderReportView.xaml`. Print (`FlowDocument`)/Excel (`ClosedXML`) cũng bỏ 2 cột này — đổi từ 12 cột xuống còn 10 cột (Mã hàng/Tên hàng/ĐVT + 7 cột số liệu), `TotalsRow()` đổi `ColumnSpan` từ 5→3 cho khớp.
  - Sort trong `RebuildDisplayRows` đơn giản hoá: vì `Aggregate()` LUÔN ghi danh tính vào `ProductName` bất kể là dimension gì, sort chỉ cần `OrderBy(r => r.ProductName)` — bỏ hẳn `PropertyNameFor`/`ValueFor` (dead code, không cần switch theo dimension nữa vì chỉ còn 1 field để sort).
  - Bài học: khi 1 yêu cầu ngắn gọn ("remove X thay bằng Y") có thể hiểu theo nhiều cách kiến trúc khác nhau (xoá hẳn X dùng Y có sẵn riêng, VS gộp X+Y thành 1), nên bám sát VÍ DỤ CỤ THỂ user đưa ra (khối text "Centella / Phương Hoa Spa") làm nguồn sự thật thay vì suy diễn thêm — lần trước đã bỏ qua ví dụ cụ thể để chọn 1 cách hiểu khác, gây revert công sức 2 lượt liên tiếp.*
*Updated 2026-07-18 (đổi icon collapse/expand từ chevron mặc định OS sang "−"/"+"): `Expander` mặc định của WPF dùng mũi tên xoay (▸/▾) theo theme hệ điều hành — theo yêu cầu đổi sang glyph "−" (khi mở)/"+" (khi đóng) trong 1 ô vuông viền, giống ảnh tham chiếu MISA. Viết `Expander.Template` custom hoàn toàn (thay vì chỉ style nội dung Header như trước) — bên trong là `ToggleButton` với `ToggleButton.Template` riêng: 1 `Border` 20×20 viền `AppColor.TextBrand` chứa `TextBlock` glyph, `ControlTemplate.Trigger` đổi text "−"→"+" khi `IsChecked=False`; `ContentPresenter ContentSource="Header"` hiện phần header cũ (Grid + converter bindings, không đổi) ngay bên phải glyph. `IsExpanded` vẫn bind 2 chiều tới `ToggleButton.IsChecked` qua `RelativeSource TemplatedParent` nên hành vi expand/collapse giữ nguyên, chỉ đổi phần hiển thị icon.*
*Updated 2026-07-25 (redesign UI In hóa đơn theo ảnh tham chiếu): thêm logo công ty (`Assets/Images/lamour-logo.png`, mới copy vào project + đăng ký `<Resource>` trong `DesktopLamour.csproj`) hiển thị trong header 2 cột (logo trái 160px, thông tin công ty căn trái bên phải — trước đây center 1 cột không logo); thêm khung viền ngoài màu `#9DC1E0` bọc toàn bộ hóa đơn (kỹ thuật: 1 `Table` 1-ô, add mọi block khác vào `TableCell.Blocks` của ô đó thay vì `doc.Blocks` trực tiếp, vì `FlowDocument` không có `Border` bao nhiều block cùng lúc); dòng "GHI CHÚ ĐƠN HÀNG" đổi từ ẩn khi rỗng sang LUÔN hiển thị có border; dòng "Tổng tiền thanh toán" cũng thêm border cùng kiểu; bỏ toàn bộ `Margin` giữa Header/Tiêu đề/Thông tin KH/Bảng sản phẩm/Tổng tiền thanh toán/Ghi chú (`Thickness(0)`) — các section giờ liền kề, border chạm nhau trực tiếp, chỉ giữ nguyên khoảng trắng trước Ngày/chữ ký (khoảng trống có chủ đích để ký tay). Known gap: ảnh tham chiếu để trống ô CK%/Thuế suất khi = 0%, code vẫn in "0%" — ngoài phạm vi đã chốt, chưa xử lý. Không có BE change nào (thuần UI in ấn phía WPF). WPF build 0 lỗi.*
*Updated 2026-07-25 (fix layout `SalesOrderWindow` — 2 bug độc lập): (1) User báo `DataGrid` tab "1. Hàng tiền" không hiện (kể cả header cột) lúc mở window, chỉ hiện lại sau resize/maximize — điều tra xác nhận: pre-existing (không liên quan code mới), ảnh hưởng cả đơn mới/cũ, không crash (`crash_log.txt` trống). Giả thuyết: rendering-tier glitch của WPF khi chạy qua GPU ảo hoá UTM VM — đề xuất test registry `HKCU\SOFTWARE\Microsoft\Avalon.Graphics\DisableHWAcceleration=1`, **user chưa xác nhận kết quả, vẫn OPEN** (xem Known Issues #7). (2) User báo khoảng trắng lớn giữa vùng "Hàng tiền" và footer "Tổng tiền hàng" khi resize/maximize cửa sổ to — thử qua 3 phương án: (a) đổi hết `RowDefinitions` sang `Auto` + `MaxHeight` cho `DataGrid`/`TabControl` → THẤT BẠI, phát hiện gotcha WPF: set `MaxHeight` không kèm `Height` khiến control có `ScrollViewer` nội bộ (`TabControl`, `DataGrid`) phình lên đúng bằng `MaxHeight` thay vì co theo nội dung thật; (b) thêm `Window.SizeToContent="Height"` → THẤT BẠI, xung đột với row `*` (Star row đo ra 0 khi `SizeToContent` dùng `availableSize=Infinity`); (c) **bản chốt**: revert gần nguyên bản gốc — root `Grid` Row 3 (`TabControl`) và `TabItem` "Hàng tiền" Row 0 (`DataGrid`) đều `Height="*"` (không `MaxHeight`/`VerticalAlignment="Top"`), chỉ đổi Footer (root Grid Row 5) từ `Height="Auto"` → `Height="100"` cố định — `DataGrid` co giãn lấp đầy tab, "+ Thêm dòng" sát dưới nó, Footer luôn sát đáy cửa sổ. User xác nhận đúng ý muốn. Không có BE change nào. WPF build 0 lỗi mỗi bước.*
*Updated 2026-07-25 (hàng khuyến mại: giá/CK/thuế = 0 + ẩn cột khi in): theo yêu cầu, dòng có `IsPromotion=true` giờ luôn có `UnitPrice=0`/`DiscountRate=0`/`TaxRate=0` (→ `Amount`/`TaxAmount`=0). **BE** (`CreateSalesOrderUseCase`/`UpdateSalesOrderUseCase`) ép các giá trị này về 0 khi `dto.IsPromotion=true`, bất kể client gửi gì lên (authoritative, khớp pattern `TaxRate` sẵn có). **WPF** `SalesOrderLineItem.IsPromotion` setter: tick → zero ngay 3 field trên; bỏ tick → khôi phục `UnitPrice`/`TaxRate` từ `SelectedProduct` (nếu đã chọn SP) giống lúc mới chọn sản phẩm. `SalesOrderWindow.xaml`: cột "Đơn giá"/"Tỷ lệ CK(%)" thêm `CellStyle` với `DataTrigger Binding="{Binding IsPromotion}"` → `IsEnabled=False` + nền xám khi là dòng KM (nhất quán với "Thành tiền"/"Thuế suất" vốn đã read-only). `SalesOrderPrintWindow.xaml.cs`: dòng KM khi in chỉ hiện STT/Tên sản phẩm/SL, 5 cột còn lại để trống thay vì hiện "0"/"0%". Không cần DTO/migration mới (mọi field đã có sẵn). Cả BE lẫn WPF build 0 lỗi.

Trong lúc test tính năng trên, phát hiện thêm 1 bug không liên quan (lần đầu test thật code redesign header logo hóa đơn ở bản update trước — trước giờ chỉ verify qua HTML mockup, chưa chạy thật): header logo dùng `Table` 2 cột lồng bên trong `content` (chính nó là 1 `TableCell` của bảng khung viền ngoài) khiến cột info bị đo ra ~0px, chữ "CÔNG TY TNHH..." wrap 1 ký tự/dòng dọc mép phải trang — cùng họ bug Auto/Star đo ra 0 đã gặp ở `SalesOrderWindow.xaml` nhưng lần này ở tầng `Table`/`TableColumn`. Fix: bỏ `Table` lồng nhau, thay bằng `System.Windows.Documents.Floater` (cơ chế FlowDocument chuyên cho "ảnh trôi nổi 1 bên + chữ bọc quanh", không có failure mode này) — logo `Floater Width=170 HorizontalAlignment=Left` nằm trong `Paragraph.Inlines`, các dòng công ty nối bằng `LineBreak()`. Xóa `LeftLine()` helper (không còn nơi gọi). WPF build 0 lỗi.*
*Updated 2026-07-31 (drill-down: báo cáo tổng hợp → "Sổ chi tiết bán hàng"): double-click 1 dòng bất kỳ trong `SalesOrderReportView` (áp dụng cho cả 7 kiểu "Thống kê theo") → mở trang mới `SalesOrderReportDetailView` liệt kê từng dòng chứng từ khớp đúng dimension của dòng vừa click. **Không cần đổi BE** — hồi sinh endpoint cấp DÒNG `GET /api/v1/sales-orders/report` (đã tồn tại từ 2026-07-16 nhưng bị bỏ rơi từ 2026-07-18 khi màn báo cáo đổi sang bảng tổng hợp) cùng toàn bộ layer WPF liên quan (`Domain/Models/SalesOrderReportLineItem.cs`, `IGetSalesOrderReportUseCase`, `ISalesOrderService.GetReportAsync` — trước đây note "LEGACY", giờ dùng lại đúng nghĩa). Thêm mới: `Domain/Models/SalesOrderDetailFilter.cs`, `Views/SalesOrderReportDetailView.xaml(.cs)`, `ViewModels/SalesOrderReportDetailViewModel.cs`; route `NavigationRoutes.SalesOrders.ReportDetail`. `ReportDisplayRow` thêm `ProductId?`/`CustomerId?`/`EmployeeId?` (set qua `Aggregate()` cho inner dimension + `SetOuterId()` cho outer dimension của report 2 vế) để 1 dòng tổng hợp biết chính xác nó đại diện ai — với report 2 vế (vd "Khách hàng & mặt hàng"), drill-down lọc theo **cả 2 chiều**. `SalesOrderReportViewModel` thêm `DrillDownCommand`, build `SalesOrderDetailFilter` (ID từ dòng click + Ngày/ĐVT/Nhóm VTHH kế thừa từ `CurrentFilter`); trigger qua `ReportGrid.MouseDoubleClick` (code-behind đọc `SelectedItem`). Known gap: double-click trúng dòng GROUP HEADER (Expander, không phải data row thật) không làm gì nếu chưa từng chọn dòng nào — nhưng dùng lại selection cũ nếu trước đó đã chọn dòng khác, chưa chặn. Known gap khác: sổ chi tiết chỉ có dữ liệu bán hàng (`SalesOrderLine`), chưa gộp Hàng bán bị trả lại như `/summary-report` đã làm — tổng số có thể không khớp tuyệt đối "Doanh thu thuần" nếu có phát sinh trả lại trong kỳ; đã note với user, ngoài phạm vi lần này. Cả BE lẫn WPF build 0 lỗi (BE không đổi code, chỉ đổi ghi chú doc).*
*Updated 2026-08-06 (fix khoảng cách giữa các hàng khi in hóa đơn): user báo hàng "Tổng tiền thanh toán" và "GHI CHÚ ĐƠN HÀNG" nhìn tách rời khỏi bảng sản phẩm khi in (dù `Margin=0` từ bản fix 2026-07-25) — nguyên nhân là 3 `Table` riêng biệt, mỗi bảng tự có viền ngoài nên 2 viền liền kề chồng lên nhau thành khoảng cách/đường đôi. Gộp cả 3 thành 1 `Table` duy nhất (2 hàng cuối `ColumnSpan=8`) — xem chi tiết mục "Gộp Tổng tiền thanh toán/GHI CHÚ ĐƠN HÀNG..." phía trên. Xoá `ProductTableWidth` (không còn dùng). Không đổi BE. WPF build 0 lỗi.*
*Updated 2026-08-09 (Trừ cọc — feature mới, đi qua 2 lần redesign theo phản hồi user): mục tiêu — cho phép trừ tiền cọc (đã ghi nhận qua module `Deposits` mới ở BE, xem `Features/Deposits/docs/deposits.md`) vào 1 Chứng từ bán hàng. **BE không đổi gì thêm** ở lần này — dùng nguyên endpoint `POST /api/v1/deposit-deductions` đã có sẵn từ khi xây module Deposits.
  - **Bản đầu (đã revert)**: 1 dòng đặc biệt TỰ ĐỘNG chèn ở đầu `Lines` khi khách hàng có cọc khả dụng, có `ComboBox` riêng chọn cọc luôn hiện trong ô "Tên hàng". User phản hồi 2 lần liên tiếp: (1) muốn Mã hàng/Tên hàng hiện tĩnh như 1 dòng sản phẩm thật (`DC00001` / `Trừ cọc`) thay vì combo nổi bật choán ô; (2) sau khi sửa xong bản (1), user chỉ ra muốn bỏ hẳn cơ chế tự động chèn, thay bằng chọn thủ công qua dropdown sản phẩm — **quyết định cuối cùng ở mục dưới**.
  - **Bản chốt — "Trừ cọc" là 1 lựa chọn trong dropdown sản phẩm** (giống chọn 1 sản phẩm bình thường qua "+ Thêm dòng"): thêm `Domain/Models/DepositProductPickerItem.cs` (`ISearchableItem` bọc `DepositResponseDto`, `Id` âm tránh đụng `Product.Id`, `DisplayText` hiện số dư). `SalesOrderViewModel`: field `_depositPickerItems` (rebuild trong `LoadAvailableDepositsAsync` mỗi khi đổi khách hàng, từ `IGetDepositsByCustomerUseCase` đã có sẵn) được trộn **ở đầu** `_allProducts` trong cả `ResetProductFilter`/`FilterProductsByCode`/`FilterProductsByName` (nên luôn ở đầu list kể cả khi gõ tìm, và tự lọc theo `Code`/`Name` giống sản phẩm thật). `SalesOrderLineItem.SelectedProduct` setter thêm nhánh `is DepositProductPickerItem` (set `IsDepositDeductionRow=true`, `LinkedDeposit`, zero hoá các field không liên quan) song song nhánh `is Product` cũ (nay có thêm bước khôi phục ngược nếu đổi từ dòng Trừ cọc sang chọn lại sản phẩm thật). `LinkedDeposit` setter tự gán `ProductCode`/`ProductName` — nhờ vậy Mã hàng/Tên hàng dùng lại NGUYÊN `TextBlock`/`CellEditingTemplate` gốc của cột sản phẩm, không cần custom template riêng cho dòng Trừ cọc (đã thử ở bản đầu, revert vì thừa phức tạp).
  - `Amount` setter: nếu `IsDepositDeductionRow` thì luôn lưu `-Math.Abs(value)` — user gõ số dương bình thường vào "Thành tiền", tự động âm hoá phía dưới; bỏ qua toàn bộ logic "thành tiền thủ công"/back-calculate Đơn giá (vô nghĩa với `Quantity=0`).
  - `RecalculateTotals()`: `TotalAmount`/`TotalDiscount`/`TotalPayment`/`TotalTaxAmount` CHỈ Sum trên dòng không phải Trừ cọc (khớp cách BE tính, BE hoàn toàn không biết về Trừ cọc); riêng `GrandTotal` (= "Tổng thanh toán (gồm thuế)" trên UI) cộng thêm Σ(Amount của các dòng Trừ cọc, đã âm sẵn) — quyết định có chủ đích sau khi user hỏi "sao Tổng thanh toán chưa trừ" và xác nhận số đúng nằm ở ô `GrandTotal`, không phải `TotalPayment`.
  - `SaveAsync`: `Lines.Count(!IsDepositDeductionRow) == 0` mới báo lỗi "chưa nhập mặt hàng" (dòng Trừ cọc không tính); tìm `depositLine` (đã chọn cọc VÀ có nhập tiền, bỏ qua nếu dòng tồn tại nhưng để trống) → validate `|Amount| <= RemainingBalance` trước khi gọi Create/Update → **sau khi đơn lưu thành công** mới gọi `ICreateDepositDeductionUseCase` với `SalesOrderId` vừa tạo — lỗi ở bước này chỉ hiện `MessageBox` cảnh báo riêng, đơn hàng vẫn giữ nguyên (không rollback). `BuildCreateRequest`/`BuildUpdateRequest`/`BuildPreviewOrderDto` đều lọc `!IsDepositDeductionRow` trước khi map `SalesOrderLineDto[]` — dòng Trừ cọc không bao giờ gửi lên BE hay in ra hoá đơn.
  - `SalesOrderWindow.xaml`: `Window.Resources` thêm `Style x:Key="DisabledForDepositRow"` (disable + tô xám ô khi `IsDepositDeductionRow=True`) áp cho Hàng KM/TK công nợ/TK doanh thu/ĐVT/Số lượng; Đơn giá/Tỷ lệ CK(%) thêm `DataTrigger` thứ 2 (song song trigger `IsPromotion` có sẵn) vào đúng `CellStyle` cũ. Cột Mã hàng/Tên hàng KHÔNG bị disable (phải giữ double-click-để-đổi-cọc hoạt động). Tab 6 "Thông tin bổ sung" quay lại nguyên trạng 3 field gốc (Ghi Chú/PT Giao hàng/PT Thanh toán) — phần Trừ cọc ở đây đã bị revert hoàn toàn sau redesign lần 2.
  - Bài học (giống bài học đã ghi ở entry 2026-07-18 "SỬA LẠI"): 1 yêu cầu tưởng đơn giản ("hiện trừ cọc trong list sản phẩm") có 2 cách hiểu kiến trúc khác xa nhau (auto-insert row có combo riêng, VS chọn thủ công qua dropdown sản phẩm dùng chung) — user phải test thật trên UTM và phản hồi 2 vòng thì mới chốt đúng ý; hỏi làm rõ trước khi build lại giúp tránh vòng 3.
  - Trong lúc debug tính năng này, phát hiện + xử lý xong 1 sự cố môi trường không liên quan code: build trên UTM báo `CS2012: Cannot open ...DesktopLamour.dll ... being used by another process` — do nhiều tab PowerShell còn sót tiến trình `dotnet`/`DesktopLamour.exe` cũ giữ khoá file (không phải cache/sync lỗi như nghi ngờ ban đầu) — `Get-Process dotnet, DesktopLamour | Stop-Process -Force` + `dotnet build-server shutdown` trước khi build lại là bước bắt buộc mỗi khi gặp lại lỗi này.
  - Cả BE lẫn WPF build 0 lỗi (BE không đổi code lần này). **User đã test thật trên UTM và xác nhận ổn** (full luồng: chọn khách hàng → "+ Thêm dòng" → double-click chọn "Trừ cọc" trong dropdown → nhập số tiền → Ghi sổ → Tổng thanh toán (gồm thuế) trừ đúng → Phiếu cọc giảm số dư → Báo cáo trừ cọc hiện dòng mới).*
*Updated 2026-08-22 (loạt fix + feature mới ở popup `SalesOrderWindow` — cùng phiên với migrate "Phiếu nhập kho" sang `AppSearchableComboBox`, xem `Warehouse/docs/warehouse.md`):*
  - **Migrate cột "Mã hàng"/"Tên hàng" sang `AppSearchableComboBox`**: trước đó dùng `ComboBox` thường + code-behind chắp vá trong `SalesOrderWindow.xaml.cs` (`OnProductCellTextChanged` bắt `TextChangedEvent` bubble từ `LinesDataGrid` để tự gọi `FilterProductsByCode`/`FilterProductsByName` + mở dropdown thủ công, `LinesDataGrid_PreparingCellForEdit` vá lỗi WPF mất ký tự đầu khi gõ, `RestoreTypedTextDeferred` chống Text/con trỏ nhảy loạn khi dùng bộ gõ tiếng Việt Unikey — ~80 dòng, xem lịch sử trước 2026-08-22 nếu cần đối chiếu). Migrate thẳng sang `controls:AppSearchableComboBox` (đã ổn định từ khi dùng cho "Phiếu nhập kho"/"Đối tượng"/"NV bán hàng") — xoá sạch code-behind vá lỗi trên, xoá `FilterProductsByCode`/`FilterProductsByName`/diff-based `RefreshProducts` khỏi `SalesOrderViewModel` (không cần nữa vì `AppSearchableComboBox` tự lọc nội bộ theo Code/Name/Phone mỗi khi gõ — xem `PopulateFiltered` trong control); `ResetProductFilter()` đơn giản hoá thành `Products.Clear()` + `foreach Add()` thẳng. "Trừ cọc" (`DepositProductPickerItem` trộn đầu `_allProducts`) không đổi hành vi gì — vẫn hoạt động nguyên vẹn qua migrate này.
  - **Fix "Hàng KM" không tick được** (`DataGridCheckBoxColumn` → `DataGridTemplateColumn`): user báo tick "Hàng KM" nhưng Thành tiền không về 0, Tổng tiền hàng không đổi — xác nhận qua số liệu (Tổng tiền hàng vẫn cộng cả dòng đã tick) rằng `IsPromotion` chưa từng thật sự đổi thành `true`, dù checkbox NHÌN đã tick. Nguyên nhân: lỗi kinh điển của `DataGridCheckBoxColumn` — click đầu tiên trên 1 cell chưa phải "current cell" chỉ chọn cell, không forward click tới CheckBox để toggle+commit. Fix: đổi hẳn cột "Hàng KM" sang `DataGridTemplateColumn` với `CheckBox` đặt thẳng trong `CellTemplate` (`IsChecked="{Binding IsPromotion, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}"`) — checkbox nhúng kiểu này luôn tương tác được ngay, không cần "vào edit mode" trước, nên 1 click là toggle+commit ngay, không còn cần cell đã "current".
  - **Fix "Thuế suất" hiện `800%` thay vì `8%`**: `ConverterParameter="0\%"` (dấu `\` để .NET hiểu `%` là ký tự literal, không nhân giá trị lên 100 lần khi format) viết trong cú pháp `{Binding TaxRate, Converter=..., ConverterParameter=0\%}` rút gọn — dấu `\` bị nuốt mất bởi ngữ pháp escape của MarkupExtension trước khi tới `BlankPreserveConverter`, khiến converter nhận đúng `"0%"` (format percent chuẩn .NET, LUÔN nhân 100) → `TaxRate=8` hiện `"800%"`. Fix: viết lại `Binding` dạng mở rộng `<DataGridTextColumn.Binding><Binding Path="TaxRate" Converter="{StaticResource BlankPreserveConverter}" ConverterParameter="0\%"/></DataGridTextColumn.Binding>` — ở dạng attribute XML thường (không qua cú pháp `{...}`), `\` không có ý nghĩa escape đặc biệt nên `"0\%"` giữ nguyên đúng 3 ký tự cần thiết.
  - **Fix banner lỗi không tự ẩn**: banner đỏ (ví dụ "Các sản phẩm không đủ tồn kho") chỉ được `HasError = false` ở đầu `SaveAsync` — sửa/xoá dòng gây lỗi xong mà chưa bấm "Ghi sổ" lại thì banner vẫn còn nguyên, gây hiểu nhầm chưa sửa được. Fix: `OnLinesOrTotalsChanged()` (hook có sẵn, chạy mỗi khi `Lines` thêm/bớt/1 field đổi) giờ tự `HasError = false; ErrorMessage = string.Empty;` mỗi lần — banner biến mất ngay khi user chỉnh lại form, không cần đợi lần Ghi sổ kế tiếp.
  - **Fix cột phụ thuộc (ĐVT/Đơn giá/TK...) không tự hiện ngay sau khi chọn sản phẩm**: chọn xong sản phẩm (click item trong `AppSearchableComboBox`) — ViewModel đã set đúng `Unit`/`UnitPrice`/`ReceivableAccount`/... ngay trong `SelectedProduct` setter, nhưng `DataGrid` không tự vẽ lại các cell KHÁC cùng dòng khi dòng đó còn ở trạng thái "edit" của riêng cell Mã/Tên hàng. Fix: `AppSearchableComboBox` thêm `RoutedEvent SelectionCommittedEvent` (bubble, raise trong `SelectItem()` — chỉ bắn khi user CLICK CHỌN THẬT, không bắn khi gõ tay tự do); `SalesOrderWindow` constructor `AddHandler` event này trên `LinesDataGrid`, gọi `LinesDataGrid.CommitEdit(DataGridEditingUnit.Row, true)` qua `Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, ...)` (trì hoãn để tránh đụng state máy edit nội bộ DataGrid ngay trong lúc nó còn xử lý click vừa rồi) — chọn xong là toàn bộ dòng hiện đủ ngay, không cần Tab/click ra ngoài.
  - **Trừ cọc — fix mất khoản trừ khi mở lại chứng từ + tự gợi ý số tiền**: `PopulateFormFromCurrentAsync` trước đó chỉ nạp lại `SalesOrderLine` thật, KHÔNG nạp lại `DepositDeduction` đã ghi sổ (entity riêng, không phải 1 `SalesOrderLine`) — mở lại 1 chứng từ đã Trừ cọc sẽ hiện lại "Tổng thanh toán (gồm thuế)" TRƯỚC khi trừ (sai), in lại từ màn này cũng sai theo. Fix: gọi thêm `IGetDepositDeductionsUseCase.ExecuteAsync(salesOrderId: CurrentOrder.Id)` (API sẵn có, không cần sửa BE) trong `PopulateFormFromCurrentAsync`, dựng lại 1 dòng "Trừ cọc" cho mỗi `DepositDeduction` tìm được với `IsLocked = true` (property mới trên `SalesOrderLineItem`) — hiện đúng số nhưng KHOÁ không cho sửa/xoá (`RemoveLine` chặn xoá dòng `IsLocked`; `SalesOrderWindow.xaml` thêm style `DisabledWhenLocked` áp cho 3 cột Mã/Tên hàng/Thành tiền — 3 cột duy nhất KHÔNG bị disable sẵn bởi style `DisabledForDepositRow` cũ) — tránh gọi lại `CreateDepositDeductionUseCase` lúc Lưu và tạo bản ghi trùng lặp. Kèm UX cải thiện theo yêu cầu tiếp: chọn "Trừ cọc" trong dropdown giờ tự điền sẵn "Thành tiền" gợi ý = `min(số dư còn lại của cọc, TotalPayment + TotalTaxAmount hiện tại)` — logic gộp vào `AttachLineHandlers` (helper mới, thay cho lambda trùng lặp trước đây giữa `AddLine()` và loop nạp lại chứng từ), bắt trên sự kiện đổi `LinkedDeposit` (KHÔNG phải `SelectedProduct` — property đó bắn `PropertyChanged` NGAY khi gán, TRƯỚC khi nhánh `DepositProductPickerItem` trong setter kịp gán `LinkedDeposit`, nên bắt ở `SelectedProduct` sẽ luôn đọc giá trị `LinkedDeposit` cũ/null).
  - **Feature mới — tách "Khách hàng" thành "Mã số KH"/"Tên Khách hàng" tuỳ chỉnh + "Địa chỉ" tuỳ chỉnh + ẩn "Tham chiếu"**: theo yêu cầu, field "Khách hàng" tách 2 ô cùng hàng — "Mã số KH" giữ nguyên `AppSearchableComboBox` cũ (set `SelectedCustomer`/`CustomerId`, không đổi); "Tên Khách hàng" là control MỚI tự viết `Shared/Controls/AppSuggestTextBox` — **cố tình KHÔNG sửa `AppSearchableComboBox` chung** (đang dùng ở rất nhiều màn khác — Kho, NV bán hàng, Đối tượng...) vì hành vi cần khác nhau về gốc: `AppSearchableComboBox.OnSearchLostFocus` LUÔN trả `SearchBox.Text` về `SelectedItem.DisplayText` nếu rời ô mà text gõ không khớp item nào (đúng ý cho 1 field bắt buộc phải là 1 item thật) — còn "Tên Khách hàng" cần NGƯỢC LẠI: gợi ý theo tên khi gõ (tái dùng `SearchableItemDropdownTextConverter` + pattern Popup/ListBox y hệt) nhưng GIỮ NGUYÊN đúng text tự do user gõ dù không khớp ai, không tự trả về tên cũ. Chọn 1 gợi ý trong `AppSuggestTextBox` set `Text = item.Name` + gọi `SuggestionPickedCommand` (mới, tương tự `AddCommand` có sẵn ở `AppSearchableComboBox`) — `SalesOrderViewModel.CustomerNameSuggestionPickedCommand` dùng để đồng bộ lại `SelectedCustomer` khi user chọn gợi ý từ đúng field này. "Địa chỉ" (field mới, `AppTextField` thường — không cần gợi ý vì không phải dữ liệu để search) đặt TRÊN "Diễn giải" trong layout (Grid row 0 Khách hàng → row 2 Địa chỉ MỚI → row 4 Diễn giải, các row sau dồn xuống 2 bậc). Cả "Tên Khách hàng"/"Địa chỉ" tự điền từ `Customer.Name`/`Customer.Address` khi chọn 1 khách hàng thật (qua `OnSelectedCustomerChanged`) nhưng cho gõ đè tự do sau đó (không đổi `CustomerId`/công nợ). Đổi "Tên Khách hàng" — từ bất kỳ nguồn nào (chọn khách hàng HAY gõ tay) — luôn đè lại "Diễn giải" = `"Bán hàng {tên}"` (giữ đúng hành vi auto-fill cũ, chỉ đổi nguồn từ `Customer.Name` cứng sang field mới `CustomerNameText`). "Tham chiếu" ẩn khỏi UI popup này (`Grid Visibility="Collapsed"`) theo yêu cầu — binding `Reference` và field ở BE giữ nguyên hoàn toàn, không xoá gì (chỉ ẩn hiển thị, không mất dữ liệu chứng từ cũ). **BE**: thêm `SalesOrder.CustomerNameOverride`/`CustomerAddressOverride` (2 migration, xem `be-window-lamour/.../Sales/docs/sales.md`) — chỉ gửi lên khi text THỰC SỰ khác giá trị thật đang chọn (`ResolveCustomerNameOverride()`/`ResolveCustomerAddressOverride()`, so sánh với `SelectedCustomer.Name`/`.Address`) để tên/địa chỉ tự đổi theo nếu khách hàng được sửa lại sau này, không "đóng băng" giá trị cũ 1 cách không cố ý. In hoá đơn: `SalesOrderPrintWindow` dùng `order.CustomerAddress` (đã resolve override từ BE, hoặc từ `BuildPreviewOrderDto` nếu chưa lưu) thay `SelectedCustomer.Address` trực tiếp; dòng "Điện thoại" bị ẨN HOÀN TOÀN (không chỉ để trống sau dấu `:`) khi `CustomerNameOverride` có giá trị — số điện thoại thật không còn khớp với tên đang hiển thị trên hoá đơn nên không in ra, tránh gây nhầm số của khách khác; áp dụng đồng nhất cho cả in ngay sau khi Ghi sổ và in preview chưa lưu.
  - Cả BE lẫn WPF build 0 lỗi mỗi bước. Chưa test thật trên UTM (chỉ build được, không chạy được WPF UI từ máy Mac) — cần user tự verify trên UTM trước khi coi là xong hẳn. Known follow-up: `SalesReturnWindow` vẫn giữ pattern `ComboBox` + code-behind vá lỗi y hệt Sales trước khi sửa lần này — candidate migrate tương tự nếu gặp lại đúng bug "gõ tên không hiện list"; 6 màn khác đang dùng `DataGridCheckBoxColumn` (`SupplierListView`, `ProductListView`, `EmployeeListView`, `WarehouseSettingListView`, `SalesOrderReportFilterWindow`, `BulkCustomerReceiptSearchWindow`) có thể mang lỗi tương tự bug "Hàng KM" nhưng chưa audit/fix.*
*Updated 2026-08-22 (chuyển nút "📊 Báo cáo" xuống toolbar `SalesOrderListView`, rồi đảo ngược lại `SalesView` NGAY TRONG NGÀY — xem chi tiết đầy đủ ở mục "Báo cáo bán hàng" phía trên): request gốc dùng "Bán hàng" 2 lần trong 1 câu ("move logic Báo cáo ở màn hình 'Bán hàng' ra màn hình 'Bán hàng'") — hiểu lầm ban đầu là chuyển ngược 2026-07-18 (tile `SalesView` → toolbar `SalesOrderListView`, bên trong "Chứng từ bán hàng"). Sau khi build xong, user vào Trang chủ → 🛒 Bán hàng và không thấy Báo cáo ở màn hub (`SalesView`) nữa, phản hồi ngay: ý thật là muốn Báo cáo hiện NGAY Ở `SalesView` (màn vào thẳng từ Trang chủ), không phải ẩn sâu trong "Chứng từ bán hàng". Đảo ngược lại: `OpenReportCommand` + `Func<SalesOrderReportFilterWindow>` factory chuyển VỀ `SalesViewModel`/tile trên `SalesView`; xoá field/constructor param tương ứng khỏi `SalesOrderListViewModel`; xoá nút khỏi toolbar `SalesOrderListView.xaml`; tile "📊 Báo cáo" chèn lại đúng vị trí cũ trên `SalesView.xaml` (giữa "Hàng bán bị trả lại" và "Phiếu cọc"). Kết quả ròng: không đổi gì so với trước khi bắt đầu đợt sửa 2026-08-22 này. Bài học: khi 1 câu yêu cầu nhắc tên màn hình giống nhau 2 lần, nên hỏi lại/xác nhận cụ thể ĐÚNG 2 màn hình khác nhau nào trước khi build, thay vì đoán theo ngữ cảnh code. Không có BE change nào. WPF build 0 lỗi mỗi bước. Chưa test thật trên UTM.*

*Updated 2026-08-22 (panel "📊 Báo cáo theo Mặt hàng" nhúng thẳng trên `SalesOrderListView`): theo yêu cầu, khi vào "Chứng từ bán hàng" tự động hiện luôn 1 bảng tổng hợp bán hàng theo Mặt hàng, kỳ Đầu tháng đến hiện tại — không cần bấm nút "📊 Báo cáo" riêng nữa. Đã hỏi lại trước khi build vì đây là 1 khu vực UI mới, không phải chỉ wiring lại chỗ đặt nút như 2 request trước. Chốt: (1) nhúng panel thật (không auto-navigate sang trang báo cáo, không chỉ đổi filter mặc định của popup); (2) dữ liệu = bảng tổng hợp theo Mặt hàng, KHÔNG lọc thêm Nhân viên/Khách hàng/ĐVT/Nhóm VTHH; (3) đặt ngay dưới Toolbar actions, trên Filter bar, có nút thu gọn/mở rộng (mặc định mở); (4) tự load lại mỗi khi `LoadSalesOrdersAsync` chạy lại (Thêm/Sửa/Treo/Xóa/Lọc).
  - **`SalesOrderListViewModel`**: inject thêm `IGetSalesOrderSummaryReportUseCase` (đã đăng ký sẵn theo TYPE trong DI từ tính năng báo cáo tổng hợp 2026-07-18, không cần đăng ký thêm). Thêm `IsReportPanelExpanded` (mặc định `true`), `IsReportLoading`, `HasReportError`, `ReportErrorMessage`, `HasReportRows`, `ObservableCollection<ProductSalesSummaryRow> ReportRows`, `ToggleReportPanelCommand`. Thêm `LoadReportPanelAsync()` — gọi `_getSummaryReport.ExecuteAsync(null, null, null, null, null, startOfMonth, today, ct)` (không filter theo product/employee/customer/unit/category, chỉ khoảng ngày), `GroupBy(l => l.ProductId)` rồi `Sum` từng field số (`QuantitySold`/`SalesAmount`/`DiscountAmount`/`ReturnQuantity`/`ReturnValue`/`NetRevenue`) — gộp mọi khách hàng/nhân viên của cùng 1 sản phẩm thành 1 dòng duy nhất, giống đúng cách `SalesOrderReportViewModel` xử lý "Thống kê theo" = "Mặt hàng" (nhưng viết lại độc lập, không tái dùng `ReportDisplayRow`/`GroupingsByType` vì panel này không cần đổi "Thống kê theo" hay filter gì khác — chỉ 1 chế độ cố định). `LoadReportPanelAsync()` gọi ở CUỐI `LoadSalesOrdersAsync()` (sau khối `try/catch/finally` tải danh sách chứng từ) — 2 lần load độc lập nhau về mặt filter (list dùng `FilterFromDate`/`FilterToDate` do user chọn, panel LUÔN cố định đầu-tháng-đến-hôm-nay) nhưng CÙNG trigger — bất kỳ hành động nào gọi `LoadSalesOrdersCommand`/`LoadSalesOrdersAsync` (Thêm/Sửa/Treo/Xóa/Lọc/mở màn hình lần đầu qua `Loaded` event có sẵn trong `SalesOrderListView.xaml.cs`) đều tự kéo theo reload panel, không cần sửa gì thêm ở các command đó.
  - Thêm mới `Domain/Models/ProductSalesSummaryRow.cs` — model hiển thị 1 dòng/sản phẩm đã cộng dồn (`ProductCode`/`ProductName`/`Unit`/`QuantitySold`/`SalesAmount`/`DiscountAmount`/`ReturnQuantity`/`ReturnValue`/`NetRevenue`), tách riêng khỏi `SalesOrderSummaryLineItem` (vốn là 1 dòng/triple product-customer-employee CHƯA gộp) vì panel này luôn hiển thị Ở MỨC ĐÃ GỘP, không cần giữ `CustomerId`/`EmployeeId`.
  - **`SalesOrderListView.xaml`**: thêm 1 `RowDefinition Height="Auto"` mới (giữa Toolbar actions và Filter bar) — `AppLoadingOverlay` gốc đổi `Grid.RowSpan="4"` → `"5"`; Filter bar đổi `Grid.Row="2"` → `"3"`; Grid chứa DataGrid+footer đổi `Grid.Row="3"` → `"4"` (không đổi nội dung bên trong 2 khối này, chỉ dịch số hàng). Panel mới = 1 `Border` cùng style với Toolbar/Filter bar (`AppColor.BackgroundPrimary`, border mỏng, `CornerRadius="8"`) chứa: hàng tiêu đề (`AppLabel` + `AppButton.Tertiary.Medium` toggle — nội dung nút đổi qua 2 `TextBlock` "▲ Thu gọn"/"▼ Mở rộng" ẩn/hiện bằng `BoolToVisibilityConverter`/`InverseBoolToVisibilityConverter` có sẵn, không cần converter mới); nội dung thu gọn được (`Grid` với `Visibility` bind `IsReportPanelExpanded`) chứa `AppLoadingOverlay` riêng (`IsReportLoading`) + label lỗi (`HasReportError`) + label rỗng (`!HasReportRows`) + `DataGrid` nhỏ (`MaxHeight="240"`, `CanUserSortColumns="False"`, 9 cột: Mã hàng/Tên hàng/ĐVT/SL bán/Doanh số bán/Chiết khấu/SL trả lại/GT trả lại/Doanh thu thuần — cột cuối tô `AppColor.TextBrand` + `SemiBold` giống các cột "tổng" khác trong app).
  - Không có BE change nào — dùng nguyên `GET /api/v1/sales-orders/summary-report` đã có sẵn từ 2026-07-18. WPF build 0 lỗi. Chưa test thật trên UTM.*

*Updated 2026-08-22 (sửa lại vị trí panel "📊 Báo cáo theo Mặt hàng" — chuyển từ `SalesOrderListView` sang `SalesView`): entry ngay phía trên mô tả bản build đầu tiên đặt panel trên `SalesOrderListView` ("Chứng từ bán hàng") — hiểu nhầm câu request gốc `"Bán hàng" screen (Quản lý chứng từ"`. Sau khi build xong, user gửi screenshot màn hub `SalesView` (title "Bán hàng", subtitle **"Quản lý chứng từ bán hàng"** — chính subtitle này mới là thứ request gốc nhắc tới trong ngoặc, KHÔNG phải màn "Chứng từ bán hàng" riêng) và hỏi "màn hình này có thay đổi gì đâu" — xác nhận lại ý muốn: panel phải nằm ngay trên `SalesView` (hub), không phải sau khi bấm vào tile "Chứng từ bán hàng".
  - Gỡ toàn bộ phần đã thêm khỏi `SalesOrderListViewModel`/`SalesOrderListView.xaml` (field `_getSummaryReport`, 5 property `IsReportPanelExpanded`/`IsReportLoading`/`HasReportError`/`ReportErrorMessage`/`HasReportRows`, `ReportRows`, `ToggleReportPanelCommand`, `LoadReportPanelAsync()`, lời gọi cuối `LoadSalesOrdersAsync()`, `RowDefinition`/`Border` panel trong XAML) — trả `SalesOrderListView` về đúng layout gốc (4 hàng: header/toolbar/filter/DataGrid).
  - Chuyển y hệt logic đó sang `SalesViewModel`/`SalesView.xaml`: inject thêm `IGetSalesOrderSummaryReportUseCase` (đã đăng ký sẵn theo TYPE trong DI, không cần đăng ký thêm); property + `ToggleReportPanelCommand`/`LoadReportPanelAsync()` y hệt bản trước (cùng công thức `GroupBy(l => l.ProductId)` + `Sum` từng field). Khác biệt duy nhất về cơ chế trigger: `SalesOrderListView` có nhiều hành động mutate data (Thêm/Sửa/Treo/Xóa/Lọc) nên gắn `LoadReportPanelAsync()` vào cuối `LoadSalesOrdersAsync()` là hợp lý; `SalesView` (hub) không có hành động nào mutate data — panel chỉ cần load 1 LẦN DUY NHẤT khi màn hình mở, nên gọi qua `Loaded` event trong `SalesView.xaml.cs` (`Loaded += async (_, _) => await viewModel.LoadReportPanelCommand.ExecuteAsync(null);`), giống hệt pattern `SalesOrderListView.xaml.cs` đã dùng cho `LoadSalesOrdersCommand`.
  - `SalesView.xaml`: panel chèn ngay sau `WrapPanel` chứa 5 tile (trong cùng `StackPanel` cuộn được của `ScrollViewer`, không phải `Grid.Row` riêng như bản `SalesOrderListView` — vì `SalesView` chỉ có 2 row Auto/*, không có toolbar/filter bar để chèn giữa) — cùng style `Border` (nền trắng, viền mỏng, `CornerRadius="8"`) và cùng bộ 9 cột DataGrid y hệt bản trước.
  - Không đổi `Domain/Models/ProductSalesSummaryRow.cs` — model này dùng chung, không thuộc riêng view nào. Không có BE change nào. WPF build 0 lỗi mỗi bước. Chưa test thật trên UTM. Bài học (lặp lại từ 2 entry trước): parse kỹ phần trong ngoặc của FEATURE_REQUEST khi nó dùng để chỉ định CHÍNH XÁC màn hình nào — đối chiếu với subtitle/title thật trên UI thay vì suy luận theo tên file code, để tránh build nhầm màn.*

*Updated 2026-08-22 (đưa toàn bộ field filter từ popup `SalesOrderReportFilterWindow` lên thẳng panel trên `SalesView`, xoá tile "📊 Báo cáo"): theo yêu cầu tiếp theo sau khi panel "Báo cáo theo Mặt hàng" đã đúng chỗ (`SalesView`) — user muốn panel đó có ĐẦY ĐỦ field lọc như popup cũ thay vì cố định "đầu tháng đến hiện tại", và xác nhận rõ: xoá luôn tile "📊 Báo cáo" + không dùng flow popup/`SalesOrderReportView` nữa — panel trên `SalesView` là cách DUY NHẤT xem báo cáo bán hàng.
  - **`SalesViewModel`**: xoá `_reportFilterWindowFactory`/`OpenReportCommand`. Thêm 3 dependency mới `IGetProductsUseCase`/`IGetEmployeesUseCase`/`IGetCustomersUseCase` (đã đăng ký sẵn theo TYPE trong DI, dùng chung ở rất nhiều màn khác — không cần đăng ký thêm). Copy nguyên logic từ `SalesOrderReportFilterViewModel` (đã ngừng dùng, xem bên dưới) vào `SalesViewModel`: `SelectedEmployee`/`SelectedCustomer`/`SelectedUnit`/`SelectedCategory`/`SelectedPeriod`/`FromDate`/`ToDate`/`AreAllProductsSelected`, collection `Employees`/`Customers`/`Units`/`Categories`/`ProductItems` (`ObservableCollection<ProductCheckItem>`), `LoadLookupsAsync()` (load song song Product/Employee/Customer qua `Task.WhenAll`, derive `Units`/`Categories` distinct từ Product), `ApplyProductFilter()` (lọc `ProductItems` theo Unit/Category đã chọn), `ApplyPeriodPreset(period)` (9 preset tính `FromDate`/`ToDate`, y hệt bản gốc). Thêm `InitializeReportPanelCommand` (gọi `LoadLookupsAsync` rồi `LoadReportPanelAsync`, dùng làm entry point duy nhất từ `Loaded` event thay vì gọi thẳng `LoadReportPanelCommand` như bản trước) và `ClearReportFiltersCommand` (reset tất cả field lọc về mặc định RỒI tự gọi lại `LoadReportPanelAsync` — khác popup cũ chỉ reset field mà không tự submit).
  - `LoadReportPanelAsync()` sửa lại — không còn hardcode `null, null, null, null, null, startOfMonth, today` nữa mà build tham số thật từ field lọc: `productIds` = `ProductItems.Where(IsSelected).Select(Id)` (rỗng → `null`, nghĩa là không lọc theo mặt hàng cụ thể nào — giữ nguyên hành vi "để trống = tất cả" của popup cũ), `SelectedEmployee?.Id`, `SelectedCustomer?.Id`, `SelectedUnit`/`SelectedCategory` (map `"Tất cả"` → `null` qua `IsAnyOption()`), `FromDate`/`ToDate`. Vẫn giữ nguyên bước `GroupBy(l => l.ProductId)` + `Sum` từng field — dimension hiển thị VẪN CỐ ĐỊNH là "Mặt hàng" (không thêm "Thống kê theo" như popup cũ có — quyết định trước đó của panel này, không đổi lại lần này vì câu hỏi chỉ xoay quanh "field filter", không phải dimension hiển thị).
  - **`SalesView.xaml`**: xoá hẳn tile "Báo cáo" (Border thứ 3 trong `WrapPanel`, giữa "Hàng bán bị trả lại" và "Phiếu cọc") — `WrapPanel` giờ còn 4 tile: Chứng từ bán hàng/Hàng bán bị trả lại/Phiếu cọc/Báo cáo trừ cọc. Panel đổi tiêu đề "📊 Báo cáo theo Mặt hàng (Đầu tháng đến hiện tại)" → "📊 Báo cáo bán hàng theo Mặt hàng" (không còn cố định kỳ báo cáo trong tiêu đề nữa vì giờ chọn được). Thêm y hệt layout filter form của `SalesOrderReportFilterWindow.xaml` cũ (2 `Grid` label+input hàng ngang: Kỳ báo cáo full-width; Từ/Đến `DatePicker`; Đơn vị tính/Nhóm VTHH `ComboBox`; Nhân viên/Khách hàng `AppSearchableComboBox`) + checklist Mặt hàng (`DataGrid` với `DataGridCheckBoxColumn` + "Chọn tất cả", `MaxHeight="160"` để không chiếm quá nhiều chỗ trên 1 panel nhúng) + 2 nút "🔍 Lọc" (`LoadReportPanelCommand`)/"Xóa điều kiện" (`ClearReportFiltersCommand`) — đặt NGAY TRÊN khu vực k queết quả (trước đây ẩn trong popup riêng, giờ luôn hiện sẵn khi panel mở rộng).
  - `SalesView.xaml.cs`: `Loaded` event đổi từ gọi `LoadReportPanelCommand` sang `InitializeReportPanelCommand` (cần load lookup Employee/Customer/Product/Unit/Category trước khi user có thể chọn field nào, không chỉ load thẳng báo cáo như bản trước).
  - **Chưa xoá file**: `SalesOrderReportFilterWindow.xaml(.cs)`, `SalesOrderReportFilterViewModel.cs`, `SalesOrderReportView.xaml(.cs)`, `SalesOrderReportViewModel.cs`, `Domain/Models/ReportDisplayRow.cs`, `Domain/Models/SalesOrderReportTypes.cs`, route `NavigationRoutes.SalesOrders.Report`, và các dòng DI liên quan trong `HomeServiceCollectionExtensions.cs` VẪN CÒN TRONG CODE nhưng không còn ai gọi tới (không có navigation entry point nào trỏ vào `SalesOrderReportView` nữa sau khi xoá `OpenReportCommand`) — cố ý CHƯA xoá vật lý các file này trong lần sửa này vì đây là hành động khó đảo ngược (mất luôn: 7 kiểu "Thống kê theo" với group/subtotal, Print, Xuất Excel, nút "Chọn tham số" mở lại filter tại chỗ) — cần user xác nhận thêm 1 lần nữa nếu muốn xoá hẳn các file này.
  - Known issue kế thừa (không phải lỗi mới): cột checklist "Mặt hàng" dùng `DataGridCheckBoxColumn` y hệt bản popup cũ — đã biết bug "click đầu tiên trên cell chưa phải current cell không toggle được checkbox" (ghi nhận ở entry 2026-08-22 "Fix Hàng KM không tick được", liệt `SalesOrderReportFilterWindow` vào danh sách "chưa audit/fix") — bug này giờ theo luôn vào panel `SalesView` vì dùng chung code, chưa fix trong lần sửa này.
  - Không có BE change nào. WPF build 0 lỗi mỗi bước. Chưa test thật trên UTM.*

*Updated 2026-08-22 (ẩn section "Mặt hàng" khỏi panel báo cáo trên `SalesView`): theo yêu cầu, ẩn checklist "Mặt hàng" (label + "Chọn tất cả" + `DataGrid` checklist) khỏi UI — bọc trong 1 `StackPanel Visibility="Collapsed"`, KHÔNG xoá field/logic liên quan trong `SalesViewModel` (`ProductItems`/`AreAllProductsSelected`/`ApplyProductFilter`) để dễ mở lại sau này nếu cần (chỉ cần bỏ `Visibility="Collapsed"`). `LoadReportPanelAsync` không đổi — vì không còn cách nào tick chọn sản phẩm, `productIds` gửi lên BE sẽ luôn `null` (không lọc theo mặt hàng cụ thể), tương đương hành vi "để trống = tất cả" vẫn đúng. Đơn vị tính/Nhóm VTHH vẫn cần load `Product` list để derive distinct values nên `LoadLookupsAsync` không đổi. Không có BE change nào. WPF build 0 lỗi.*

*Updated 2026-08-22 (gọn lại filter form trên panel `SalesView`): theo yêu cầu "sắp xếp UI lại cho gọn" — bản trước dùng 2 `Grid` xếp nhiều hàng (Kỳ báo cáo chiếm nguyên 1 hàng dù chỉ cần 1 ô, Từ/Đến 1 hàng, ĐVT/Nhóm VTHH 1 hàng, Nhân viên/Khách hàng 1 hàng riêng) — tốn chiều cao và có khoảng trắng thừa cạnh "Kỳ báo cáo". Gộp cả 6 field (Kỳ báo cáo/Từ/Đến/Đơn vị tính/Nhóm VTHH/Nhân viên/Khách hàng) vào 1 `WrapPanel` duy nhất (label+control nối tiếp nhau, tự xuống hàng nếu hẹp) — khớp đúng phong cách "Filter bar" đã có sẵn ở `SalesOrderListView.xaml` (label `Margin` phải 8px, control `Height="36"`, cách field kế tiếp 20px). Không đổi field/binding/logic nào trong `SalesViewModel` — thuần sắp xếp lại layout. WPF build 0 lỗi.*

*Updated 2026-08-22 (thu nhỏ 4 tile "Nghiệp vụ bán hàng" trên `SalesView`): theo yêu cầu — 4 tile (Chứng từ bán hàng/Hàng bán bị trả lại/Phiếu cọc/Báo cáo trừ cọc) đổi `Width="176" Height="160"` → `Width="130" Height="112"`, icon `FontSize="40"` → `"26"`, margin dưới label `"0,12,0,0"` → `"0,8,0,0"`, khoảng cách giữa các tile `Margin="0,0,16,16"` → `"0,0,12,12"` — tất cả co theo cùng tỷ lệ cho gọn. Không đổi command/binding nào. WPF build 0 lỗi.*

*Updated 2026-08-22 (2 nút "← Quay lại"/"🏠 Trang chủ" cùng hàng với title "Bán hàng" trên `SalesView`): trước đó 2 nút nằm ở 1 hàng ngang riêng, phía TRÊN title "Bán hàng" (2 hàng tách biệt). Theo yêu cầu, gộp cả 2 nút VÀ title vào chung 1 `StackPanel Orientation="Horizontal"` (đều `VerticalAlignment="Center"`) — subtitle "Quản lý chứng từ bán hàng" vẫn nằm ở hàng riêng bên dưới như cũ. Không đổi command nào. WPF build 0 lỗi.*

*Updated 2026-08-22 (giảm padding header + đổi 4 tile "Nghiệp vụ bán hàng" sang layout icon+text ngang, thu nhỏ thêm): theo yêu cầu — (1) header: `Margin="24,32,24,0"` → `"24,16,24,0"` (giảm top padding), `StackPanel` nội dung cuộn `Margin="24,24,24,24"` → `"24,12,24,16"`, label "Nghiệp vụ bán hàng" `Margin` dưới `12`→`8`; (2) 4 tile đổi từ layout dọc (icon `FontSize="26"` trên, text dưới, `Border 130x112`) sang layout ngang (icon `FontSize="20"` bên trái + text bên phải cùng hàng, `VerticalAlignment="Center"` cho cả 2, `Border 210x52` — rộng hơn để chứa text ngang nhưng THẤP hơn nhiều vì không còn xếp chồng dọc) — margin giữa các tile `"0,0,12,12"` → `"0,0,12,10"`. Không đổi command nào. WPF build 0 lỗi.*

*Updated 2026-08-22 (xoá subtitle "Quản lý chứng từ bán hàng" + fix filter form vỡ dòng khi wrap trên `SalesView`): (1) xoá hẳn `AppLabel` subtitle dưới title "Bán hàng" theo yêu cầu. (2) Fix bug layout: `WrapPanel` filter form trước đó chứa 14 item RỜI (7 cặp label+control liên tiếp) — khi bề rộng không đủ, `WrapPanel` ngắt dòng giữa CHỪNG 1 cặp (ví dụ nhãn "Nhân viên:" ở cuối 1 hàng, ô `AppSearchableComboBox` của nó rớt xuống đầu hàng kế tiếp một mình, nhìn như UI bị vỡ/mất). Fix: bọc mỗi cặp label+control vào riêng 1 `StackPanel Orientation="Horizontal"` (margin phải chuyển từ control sang StackPanel bọc ngoài) — giờ `WrapPanel` chỉ ngắt dòng GIỮA các field, không bao giờ tách label khỏi control của chính nó. Không đổi binding/logic nào. WPF build 0 lỗi.*

*Updated 2026-08-22 (fix "Nhân viên"/"Khách hàng" bị cắt mất đáy + tinh chỉnh spacing filter form trên `SalesView`): root cause — `AppSearchableComboBox` (`Shared/Controls/AppSearchableComboBox.xaml`) có `FieldBorder` bên trong hardcode `Height="44"` (không bind ra ngoài), nhưng bản trước set `Height="36"` trên chính thẻ `<controls:AppSearchableComboBox>` ở `SalesView.xaml` — UserControl bị ép co xuống 36px trong khi nội dung bên trong (Border cao 44px) không co theo, dẫn tới bị crop mất ~8px đáy. Fix: đổi TẤT CẢ control trong filter form (2 `ComboBox` Kỳ báo cáo/Đơn vị tính/Nhóm VTHH, 2 `DatePicker` Từ/Đến, 2 `AppSearchableComboBox` Nhân viên/Khách hàng) sang `Height="44"` đồng bộ — vừa hết bug crop vừa đều hàng, không còn control nào cao/thấp lệch nhau trong cùng 1 hàng. Nhân tiện tinh chỉnh spacing cho "đẹp" hơn theo yêu cầu: khoảng cách giữa các field 20→24px, khoảng cách label→control 8→10px, khoảng cách xuống hàng khi wrap 8→12px, `Width` một số ô nhích lên chút (Kỳ báo cáo 150→160, Từ/Đến 125→130, ĐVT/Nhóm VTHH 130→135, Nhân viên/Khách hàng 190→200) cho thoáng hơn. Không đổi binding/logic nào. WPF build 0 lỗi.*

*Updated 2026-08-22 (thêm double-click drill-down cho panel báo cáo trên `SalesView`): theo yêu cầu, double-click 1 dòng trong bảng kết quả "Báo cáo bán hàng theo Mặt hàng" → mở "Sổ chi tiết bán hàng" (`SalesOrderReportDetailView`) lọc đúng theo `ProductId` của dòng đó, kế thừa nguyên `SelectedEmployee`/`SelectedCustomer`/`SelectedUnit`/`SelectedCategory`/`FromDate`/`ToDate` đang lọc trên panel. Tái dùng nguyên hạ tầng `SalesOrderDetailFilter`/`NavigationRoutes.SalesOrders.ReportDetail`/`SalesOrderReportDetailView` đã có sẵn từ tính năng drill-down cũ của `SalesOrderReportView` (2026-07-31) — trang đó giờ không còn ai NAVIGATE TỚI (`OpenReportCommand` đã xoá), nhưng `SalesOrderReportDetailView` vẫn là 1 ĐIỂM ĐẾN hợp lệ, độc lập với nơi nào điều hướng tới nó.
  - Thêm `ProductId` (int) vào `Domain/Models/ProductSalesSummaryRow.cs` — trước đó model chỉ có `ProductCode`/`ProductName` (đủ để hiển thị) nhưng thiếu Id thật để build filter khi drill-down; `LoadReportPanelAsync` set `ProductId = g.Key` (key của `GroupBy(l => l.ProductId)`, vốn đã tính sẵn, chỉ chưa gán ra model).
  - `SalesViewModel` thêm `DrillDownReportRowCommand` — build `SalesOrderDetailFilter { Title, ProductId, EmployeeId, CustomerId, Unit, Category, FromDate, ToDate }` từ đúng field lọc hiện tại của panel rồi `NavigateTo(NavigationRoutes.SalesOrders.ReportDetail, filter)`.
  - `SalesView.xaml`: `DataGrid` kết quả đặt tên `x:Name="ReportRowsGrid"`, thêm `SelectionMode="Single"` + `MouseDoubleClick="ReportRowsGrid_MouseDoubleClick"`. `SalesView.xaml.cs` thêm handler y hệt pattern `SalesOrderReportDetailView.xaml.cs` (`DetailGrid_MouseDoubleClick`) — đọc `SelectedItem`, check `CanExecute`, gọi `Execute`.
  - Không có BE change nào — `SalesOrderReportDetailView`/`IGetSalesOrderReportUseCase` dùng nguyên, không sửa gì. WPF build 0 lỗi.*

*Updated 2026-08-22 (tách bảng kết quả "Báo cáo bán hàng theo Mặt hàng" ra thành 1 section/card riêng trên `SalesView`): theo yêu cầu "để mình có scroll" — trước đó filter form + bảng kết quả nằm chung 1 `Border` card, bảng kết quả bị gò trong `MaxHeight="240"` chật hẹp cùng chỗ với form lọc. Tách thành 2 `Border` card riêng biệt, cùng style (nền trắng, viền mỏng, `CornerRadius="8"`, cách nhau `Margin="0,12,0,0"`):
  - Card 1: tiêu đề + nút Thu gọn/Mở rộng + filter form (Kỳ báo cáo/Từ/Đến/ĐVT/Nhóm VTHH/Nhân viên/Khách hàng) + Mặt hàng (ẩn) + nút Lọc/Xóa điều kiện — giữ nguyên nội dung, chỉ đóng `Border` sớm hơn (ngay sau nút Lọc/Xóa điều kiện).
  - Card 2 (MỚI): chỉ chứa khu vực kết quả — loading overlay/label lỗi/label rỗng/`DataGrid` (`ReportRowsGrid`). `Visibility` của CẢ CARD (không chỉ nội dung bên trong như trước) bind `IsReportPanelExpanded` — bấm "Thu gọn" ở Card 1 giờ ẩn LUÔN cả Card 2, không để lại card trắng trống phía dưới.
  - `DataGrid.MaxHeight` tăng từ `240` → `420` — giờ có nguyên 1 card riêng cho bảng nên tăng vùng hiển thị trước khi cần cuộn nội bộ (`ScrollViewer.VerticalScrollBarVisibility="Auto"` giữ nguyên).
  - Không đổi binding/command/logic nào trong `SalesViewModel`. WPF build 0 lỗi.*

*Updated 2026-08-22 (chuyển `ColumnFilterModels.cs` ra `Shared/Models`, dùng chung cho nhiều module): theo yêu cầu nhân bản tính năng filter theo cột của "Sổ chi tiết bán hàng" sang các màn "Sổ chi tiết"-style khác (Accounting/Warehouse/Deposits) — để tránh các module đó phải phụ thuộc chéo vào `Sales.Domain.Models`, chuyển `FilterOperator`/`FilterOperatorSymbols`/`NumericColumnFilter`/`DateColumnFilter` từ `Features/HomePage/Sales/Domain/Models/ColumnFilterModels.cs` sang `Shared/Models/ColumnFilterModels.cs` (namespace đổi từ `DesktopLamour.Features.HomePage.Sales.Domain.Models` → `DesktopLamour.Shared.Models`). `Shared/Converters/FilterOperatorSymbolConverter.cs`/`FilterOperatorLabelConverter.cs` cập nhật `using` theo namespace mới. `SalesOrderReportDetailView.xaml` (`xmlns:models`) và `SalesOrderReportDetailViewModel.cs` (`using`) cập nhật tương ứng — hành vi của "Sổ chi tiết bán hàng" hoàn toàn không đổi, thuần di chuyển vị trí class. WPF build 0 lỗi. Xem `Warehouse/docs/warehouse.md` cho 2 màn Warehouse mới áp dụng pattern này; Accounting (Sổ Kế Toán Chi Tiết Quỹ Tiền Mặt) và Deposits (Báo cáo đơn trừ cọc) cũng đã áp dụng nhưng chưa có doc riêng để ghi lại.

*Updated 2026-08-22 (fix cuộn ngang cho "Sổ Kế Toán Chi Tiết Quỹ Tiền Mặt" và "Báo cáo đơn trừ cọc" — ghi ở đây vì cùng đợt fix với ColumnFilterModels): cả 2 màn có cột `Width="*"` (Accounting: "Diễn giải"; Deposits: "Khách hàng" + "Diễn giải") gây lỗi WPF DataGrid quen thuộc — cột star bóp vừa khít viewport thay vì cuộn ngang. Đổi sang fixed width (Accounting "Diễn giải"→250; Deposits "Khách hàng"→170, "Diễn giải"→220), thêm tường minh `ScrollViewer.HorizontalScrollBarVisibility="Auto"`/`VerticalScrollBarVisibility="Auto"` trên `DataGrid` của cả 2 màn. Xem `Warehouse/docs/warehouse.md` cho 2 màn Warehouse cùng đợt fix này. WPF build 0 lỗi.*

*Updated 2026-08-26 (khôi phục lại tile "📊 Báo cáo" trên `SalesView`, mở lại `SalesOrderReportView`): theo yêu cầu — user muốn "báo cáo" hoạt động như tile "Phiếu cọc" (bấm vào mở hẳn 1 trang/popup riêng), không phải chỉ panel nhúng cộng-dồn-theo-Mặt-hàng cố định đang có. `SalesOrderReportFilterWindow`/`SalesOrderReportViewModel`/`SalesOrderReportView` chưa từng bị xoá vật lý (chỉ mất lối vào từ 2026-08-22, xem 3 entry phía trên) nên chỉ cần nối lại, không phải viết mới.
  - **`SalesViewModel`**: thêm lại `Func<SalesOrderReportFilterWindow> _reportFilterWindowFactory` (inject qua constructor — factory đã đăng ký sẵn trong DI từ trước, không cần đăng ký thêm) + `OpenReportCommand` — y hệt implementation gốc 2026-07-18 (`window.ShowDialog()` → `true` thì `window.BuildFilter()` → `NavigateTo(NavigationRoutes.SalesOrders.Report, filter)`).
  - **`SalesView.xaml`**: thêm lại tile "📊 Báo cáo" (cùng style/kích thước `210x52` với 4 tile kia), chèn giữa "Hàng bán bị trả lại" và "Phiếu cọc" — đúng vị trí lịch sử trước khi bị xoá.
  - Không có BE change nào. WPF build 0 lỗi. Chưa test thật trên UTM.*

*Updated 2026-08-26 (gỡ hẳn panel "📊 Báo cáo bán hàng theo Mặt hàng" nhúng trên `SalesView`): theo yêu cầu tiếp ngay sau khi khôi phục tile "📊 Báo cáo" ở trên — panel nhúng giờ trùng chức năng với tile (cả 2 đều xem báo cáo bán hàng), user chọn giữ tile (đầy đủ 7 kiểu "Thống kê theo" + In/Xuất Excel/Email/Zalo) và bỏ hẳn panel (chỉ cộng dồn cố định theo Mặt hàng). Ngược lại hoàn toàn với quyết định 2026-08-22 (lúc đó chọn giữ panel, xoá tile) — lần này đảo lại đúng theo yêu cầu mới nhất.
  - **`SalesView.xaml`**: xoá cả 2 card "Report panel" (form lọc Kỳ báo cáo/Từ-Đến/ĐVT/Nhóm VTHH/NV/KH + checklist Mặt hàng ẩn + nút Lọc/Xóa điều kiện) và "Report results" (`DataGrid ReportRowsGrid` 7 cột) — `WrapPanel` chứa 5 tile giờ là phần tử cuối cùng trong `StackPanel` cuộn được.
  - **`SalesView.xaml.cs`**: bỏ `Loaded` event handler (từng gọi `InitializeReportPanelCommand`) và `ReportRowsGrid_MouseDoubleClick` — file giờ chỉ còn constructor set `DataContext`.
  - **`SalesViewModel.cs`**: xoá toàn bộ state/logic panel — 5 property trạng thái (`IsReportPanelExpanded`/`IsReportLoading`/`HasReportError`/`ReportErrorMessage`/`HasReportRows`), 8 property filter (`SelectedEmployee`/`SelectedCustomer`/`SelectedUnit`/`SelectedCategory`/`SelectedPeriod`/`AreAllProductsSelected`/`FromDate`/`ToDate`), 5 collection (`Employees`/`Customers`/`Units`/`Categories`/`ProductItems`/`Periods`/`ReportRows`), field `_allProducts`/hằng `AllOption`, và toàn bộ method (`ToggleReportPanel`/`InitializeReportPanelAsync`/`LoadLookupsAsync`/`OnSelectedUnitChanged`/`OnSelectedCategoryChanged`/`OnSelectedPeriodChanged`/`OnAreAllProductsSelectedChanged`/`IsAnyOption`/`ApplyProductFilter`/`ApplyPeriodPreset`/`StartOfWeek`/`ClearReportFilters`/`LoadReportPanelAsync`/`DrillDownReportRow`). Constructor bỏ 4 dependency `IGetSalesOrderSummaryReportUseCase`/`IGetProductsUseCase`/`IGetEmployeesUseCase`/`IGetCustomersUseCase` — file giờ chỉ còn 6 command điều hướng/mở window (`GoBack`/`NavigateToHome`/`NavigateToSalesOrders`/`NavigateToSalesReturns`/`OpenDeposit`/`NavigateToDepositDeductionReport`) + `OpenReportCommand`.
  - Xoá hẳn `Domain/Models/ProductSalesSummaryRow.cs` — model chỉ phục vụ riêng panel này (`ReportRows`), không còn nơi nào tham chiếu sau khi gỡ panel (đã grep xác nhận trước khi xoá) — khác các file `SalesOrderReportView`/`SalesOrderReportFilterWindow` (giữ lại vì vẫn đang dùng qua tile, không phải dead code).
  - Không có BE change nào. WPF build 0 lỗi. Chưa test thật trên UTM.*

*Updated 2026-08-26 (làm đẹp lại 5 tile "Nghiệp vụ bán hàng" trên `SalesView`): theo yêu cầu — trước đó mỗi tile tự khai `Border.Style` riêng lẻ (trùng lặp 5 lần), icon emoji trơ trực tiếp trên nền trắng, hover chỉ đổi màu viền sang xám. Đổi sang:
  - 2 `Style` dùng chung trong `UserControl.Resources` — `SalesTile` (Border chính: `220x66`, bo góc `AppRadius.Large`, `DropShadowEffect` nhẹ thường trực để tạo cảm giác nổi khối, hover đổi viền sang `AppColor.BorderActive` (cam brand) + bóng đậm/rộng hơn hẳn thay vì chỉ đổi viền xám) và `SalesTileIconBadge` (khung tròn `40x40`, nền `AppColor.BackgroundBrand` — cam nhạt có sẵn trong palette, không thêm màu mới) — mỗi tile giờ chỉ còn `Style="{StaticResource SalesTile}"` thay vì khai lại y hệt 5 lần.
  - Icon đặt trong khung tròn màu thay vì trơ trên nền trắng; label đổi `FontWeight="SemiBold"` cho rõ hơn; label mục "Nghiệp vụ bán hàng" cũng đổi `SemiBold`.
  - Chỉ dùng đúng token màu có sẵn (`AppColor.BackgroundBrand`/`BorderActive`) — không đưa thêm hue mới (giữ nhất quán với phần còn lại của app chỉ dùng 1 tông cam brand làm accent).
  - Không đổi command/binding/logic nào. WPF build 0 lỗi. Chưa test thật trên UTM.*

*Updated 2026-08-28 (menu chuột phải trên `SalesOrderListView` + tính năng "Nhân bản" + cột "Diễn giải"/"Tiền thuế GTGT"): theo yêu cầu thêm right-click context menu (Thêm/Nhân bản/Xem/Xóa/Gửi email,Zalo) trên grid "Chứng từ bán hàng".
  - **`SalesOrderListView.xaml.cs`**: `OrdersGrid_PreviewMouseRightButtonDown` — tự chọn dòng nằm dưới con trỏ chuột (qua `FindAncestor<DataGridRow>` helper mới tìm ancestor từ `e.OriginalSource`) TRƯỚC khi context menu mở, để right-click 1 dòng chưa phải dòng đang chọn vẫn tác động đúng dòng đó thay vì dòng cũ.
  - **`SalesOrderListView.xaml`**: `ContextMenu` mới trên `DataGrid` — "➕ Thêm" (`AddSalesOrderCommand` có sẵn), "📋 Nhân bản" (mới), "👁 Xem" (mở read-only), "🗑 Xóa" (`DeleteSalesOrderCommand` có sẵn), submenu "📧 Gửi" chứa "Email"/"Zalo" (2 command mới).
  - **`SalesOrderListViewModel.cs`**: `DuplicateSalesOrderCommand` gọi `ISalesOrderService.DuplicateAsync(id)` (typed HttpClient → `POST /api/v1/sales-orders/{id}/duplicate`, xem `be-window-lamour/.../Sales/docs/sales.md`) rồi `LoadSalesOrdersAsync()` reload list — **bắt buộc capture `sourceId`/`sourceDocumentNumber` làm local var TRƯỚC khi gọi `LoadSalesOrdersAsync()`**: reload xoá sạch `SalesOrders` rồi add lại, việc này tự động reset `SelectedOrder` về `null` (do DataGrid `SelectedItem` TwoWay binding) — đọc `SelectedOrder.DocumentNumber` SAU reload để hiện message "Nhân bản thành công" sẽ `NullReferenceException` dù bản sao đã tạo thành công ở BE (bug đã gặp + fix trong lần build này — xác nhận qua chứng từ mới đã có trong DB dù message báo lỗi). `SendEmailCommand`/`SendZaloCommand` — tái dùng `BuildSingleOrderWorkbook` (export 1 chứng từ ra Excel, logic sẵn có từ tính năng xuất Excel) + `ReportSharingHelper` (mở app Email/Zalo với file đính kèm, cũng đã có sẵn dùng cho báo cáo khác) — không viết thêm luồng chia sẻ mới, chỉ nối 2 hạ tầng có sẵn lại cho 1 chứng từ đơn lẻ.
  - **`SalesOrderListItem.cs`**: thêm `Description` (Diễn giải), `TotalTax` (Tiền thuế GTGT) — cả 2 field đã có sẵn trên `SalesOrderResponseDto` (`Description`, `TotalTaxAmount`), chỉ trước đó chưa map lên model hiển thị của list. `SalesOrderListViewModel` thêm `TotalTaxSum` (tổng cột, hiện ở footer) — cùng công thức `Sum` như "Tổng tiền hàng" hiện có.
  - Không có BE change nào (endpoint Duplicate xem BE doc riêng). WPF build 0 lỗi.*

*Updated 2026-08-28 (chốt cuối cùng độ rộng cột hóa đơn in `SalesOrderPrintWindow`, sau nhiều vòng chỉnh vì bug wrap chữ): trải qua 4 vòng chỉnh liên tiếp — hẹp quá thì STT/Số lượng 3 chữ số bị wrap xuống dòng, TÊN SẢN PHẨM hẹp quá thì tên dài bị wrap gây lệch hàng với các cột số bên cạnh. Chốt cuối: `ProductTableColumnWidths = { 26, 84, 26, 62, 42, 82, 84, 84 }` (STT/Tên SP/ĐVT/SL/Đơn giá/Thành tiền/Thuế suất/Tổng cộng) + `HeaderFontSize = 10`; dòng tổng cộng tách thành 2 cell riêng (label + value) thay vì 1 cell gộp để căn đúng cột. **Không chỉnh lại 3 giá trị THÀNH TIỀN/THUẾ SUẤT/TỔNG CỘNG nữa** (comment cảnh báo đã thêm sẵn trong code) — đã tốn nhiều vòng lặp để tới được set số ổn định này, chỉnh lệch dù nhỏ dễ gây quay lại đúng bug wrap đã fix. WPF build 0 lỗi.*

*Updated 2026-08-31 (đổi mặc định lọc ngày trên "Chứng từ bán hàng" sang "Đầu tháng đến hiện tại"): `SalesOrderListViewModel` trước đây mặc định `FilterFromDate`/`FilterToDate` = HÔM NAY (chủ đích, comment cũ ghi rõ "giống MISA") — đổi sang đầu-tháng-đến-hôm-nay, cùng đợt đồng bộ toàn app (đã hỏi lại qua `AskUserQuestion` vì đây là quyết định có chủ đích trước đó, không phải thiếu sót — user xác nhận đổi luôn cho đồng bộ). Không có Kỳ dropdown ở màn này (chỉ 2 `DatePicker` Từ/Đến ngày) nên chỉ đổi field initializer, không thêm UI mới. Xem `SalesReturn/docs/sales-return.md` mục 6 để biết danh sách đầy đủ các màn khác cũng đổi theo cùng đợt. Không có BE change. WPF build 0 lỗi.*

*Updated 2026-11-15 (dropdown chọn sản phẩm hiện SL tồn + Giá bán, khớp MISA — WPF-only, không đổi BE): user muốn gõ tên sản phẩm trên "Chứng từ bán hàng" thì thấy luôn tồn kho và giá bán. Thêm DP `AppSearchableComboBox.ShowStockAndPrice` (mặc định `false` — các dropdown khác không đổi); khi `true`, popup rộng cố định 600px, có header cột và template `StockPriceItemTemplate`: **Mã hàng | Tên hàng | SL tồn | Giá bán** (số căn phải, vi-VN). Dữ liệu từ 3 property mới trên `Product`: `DropdownStockText` (`StockQuantity` = tổng mọi kho), `DropdownPriceText` (`SellingPrice` qua `MoneyFormat`), `IsDropdownOutOfStock` (tồn ≤ 0 → chữ đỏ đậm). Sản phẩm cọc (`IsDepositProduct`, gồm "Trừ cọc" mã 36) để trống cả 2 cột, không tô đỏ; dịch vụ vẫn hiện tồn vì BE vẫn kiểm tra tồn khi ghi sổ. Bật ở cột Mã hàng + Tên hàng của `SalesOrderWindow` và `SalesReturnWindow`. Tồn là ảnh chụp lúc mở popup chứng từ (không tự refresh) — BE vẫn chặn khi Ghi sổ nếu không đủ tồn. Test: `tests/.../Features/ProductList/ProductDropdownColumnsTests.cs` (chỉ chạy được trên Windows/UTM).*

*Updated 2026-11-15 (bỏ ô footer dư "Tổng tiền thanh toán" ở popup Chứng từ bán hàng — WPF-only): user báo footer thừa 1 ô "Tổng tiền thanh toán" (chưa thuế). Footer còn 4 ô khớp MISA: Tổng tiền hàng / Tổng tiền chiết khấu / Tổng tiền thuế / **Tổng thanh toán (gồm thuế)** (giữ nguyên tên). Chỉ bỏ phần HIỂN THỊ trong `SalesOrderWindow.xaml`; `SalesOrderViewModel.TotalPayment` vẫn được tính vì còn dùng để gửi `total_amount` lên BE và tính `GrandTotal`. Không đổi BE, không đổi cách tính, không đổi cột "Tổng tiền thanh toán" của danh sách `SalesOrderListView` hay bản in.*

*Updated 2026-11-16 (thiếu tồn kho → lưu Treo + cảnh báo, không mất đơn): user báo khi Cất chứng từ mà SP không đủ tồn thì app chỉ báo lỗi "Không thể ghi sổ"; đóng popup là mất đơn, trong khi MISA vẫn giữ đơn ở trạng thái treo. BE đổi (xem `be-window-lamour/.../Sales/docs/sales.md` mục 2026-11-16): Create/Update/Confirm thiếu tồn không còn 400 mà lưu đơn ở `Held` (Treo, không trừ kho) và trả thêm `stock_warning`. WPF: `SalesOrderResponseDto.StockWarning` (`stock_warning`); `SalesOrderViewModel.ShowStockWarningIfAny(result)` hiện `MessageBox` "Không đủ tồn kho" (danh sách SP thiếu + "đã được lưu ở trạng thái Treo") sau `SaveAsync` (Cất) và `ToggleConfirmAsync` (Ghi sổ từ đơn Treo mà vẫn thiếu). Popup GIỮ MỞ ở đơn Treo (form khóa, nhãn nút "Ghi sổ", `OrderSaved` đã bắn nên danh sách reload và hiện dòng Treo); bấm Thêm mới/Đóng để ra đơn tiếp. Lỗi khác (SP ngưng KD, thiếu Kho...) vẫn là 400 + MessageBox "Không thể ghi sổ" như cũ. Không đổi DI/service/XAML. Chưa test trên UTM thật.*

## Update — 2026-12-02: "Sổ chi tiết bán hàng" đổi bộ cột khớp MISA + hiện dòng hàng bán bị trả lại

Theo ảnh MISA (khoanh đỏ các cột cần thêm) và ảnh app (khoanh đỏ các cột cần bỏ). Phụ thuộc BE `GET /report` mới (xem `Sales/docs/sales.md` BE, mục cùng ngày).

**Cột đã BỎ:** Tỷ lệ CK(%), Thành tiền, Thuế suất, Tiền thuế, Tổng cộng (cùng 5 filter `DiscountRateFilter/AmountFilter/TaxRateFilter/TaxAmountFilter/GrandTotalFilter`, 3 tổng `TotalAmount/TotalTaxAmount/TotalGrandTotal`, và `SalesOrderReportLineItem.Amount/TaxRate/TaxAmount/DiscountRate/GrandTotal`).

**Cột đã THÊM** (thứ tự sau "Đơn giá", khớp MISA): Doanh số bán · Chiết khấu · Tổng số lượng trả lại · Giá trị trả lại · Giá trị giảm giá · Tên nhân viên bán hàng. Mỗi cột số có filter toán tử + giá trị như các cột số cũ (5 `NumericColumnFilter` mới: `SalesAmountFilter/DiscountAmountFilter/ReturnQuantityFilter/ReturnValueFilter/PriceReductionFilter`); cột nhân viên có ô lọc text `FilterEmployeeName`. Grid giờ **18 cột**; footer `ColumnDefinitions` phải khớp 18 cột này; footer có tổng SL bán, Doanh số bán, Chiết khấu, SL trả lại, Giá trị trả lại, Giá trị giảm giá. Print (17 cột) và Excel (18 cột) đổi theo cùng bộ cột.

| Quyết định | Chi tiết |
|---|---|
| Dòng trả lại là hàng riêng | `SalesOrderReportLineItem.IsReturn = true`: cột bán = 0, cột trả lại có số, Chiết khấu âm (hiện dạng "(560.000)" qua `MoneyConverter`). Tổng footer = tổng đại số nên khớp báo cáo tổng hợp |
| Double-click dòng trả lại | `OpenOrderAsync` chặn và báo "chưa mở được từ Sổ chi tiết bán hàng" — `OrderId` của dòng này là Id chứng từ TRẢ LẠI, gọi `GetSalesOrderById` sẽ sai. Mở được chứng từ trả lại từ sổ chi tiết là việc có thể làm sau |
| "Giá trị giảm giá" luôn 0 | `SalesOrderReportLineItem.PriceReductionValue => 0m` — domain chưa có giảm giá riêng (giống báo cáo tổng hợp). Giữ cột + filter + tổng để khớp MISA |
| Không đổi | Điều hướng drill-down, `SalesOrderDetailFilter`, tiêu đề, 10 cột đầu (ngày/số CT/diễn giải/khách/hàng/ĐVT) |

Build WPF 0 lỗi/0 cảnh báo. Chưa kiểm tra render trên UTM.

## Update — 2026-12-02: hộp lọc báo cáo bán hàng bắt chọn đủ từng bước + Kỳ báo cáo tự khớp ngày

Hộp `SalesOrderReportFilterWindow` ("Tổng hợp bán hàng — Bộ lọc") dùng chung cho màn hub `SalesViewModel` và nút "Chọn tham số" của `SalesOrderReportViewModel`, nên sửa 1 chỗ là áp dụng cho cả hai. Hai lỗi người dùng báo:

| Lỗi | Sửa |
|---|---|
| Bấm Từ/Đến = 30/11 mà ô "Kỳ báo cáo" vẫn hiện "Hôm nay" (hôm nay 01/12) | `OnFromDateChanged/OnToDateChanged` → `SyncPeriodWithDates()`: tự đổi Kỳ sang kỳ có sẵn khớp đúng khoảng ngày (30/11 → "Hôm qua"), không kỳ nào khớp thì "Tùy chỉnh". Kỳ đang chọn được ưu tiên nếu vẫn khớp (ngày mùng 1: "Hôm nay" và "Đầu tháng đến hiện tại" trùng khoảng). Cờ `_applyingPeriod` chặn vòng lặp khi chính code điền ngày theo kỳ. Logic khoảng ngày chuyển vào `SalesOrderReportPeriods.Range()/Match()` (dùng chung cho chọn kỳ → điền ngày và sửa ngày → khớp kỳ) |
| Không tick mặt hàng nào vẫn "Đồng ý" xem được báo cáo (rỗng = tất cả) | `Submit()` validate: phải có Từ + Đến ngày, Từ ≤ Đến, và **ít nhất 1 mặt hàng** được tick; thiếu thì hiện banner đỏ trong hộp (`HasError`/`ErrorMessage`, giống hộp Quỹ) và KHÔNG đóng hộp. Ô "Chọn tất cả" vẫn là cách tick nhanh toàn bộ |

Hệ quả cần nhớ: `ProductIds` trong `SalesOrderReportFilter` từ giờ luôn có ít nhất 1 phần tử khi đi qua hộp này; "Xóa điều kiện" xóa cả ngày + tick mặt hàng nên phải chọn lại đủ trước khi Đồng ý. Áp dụng cho MỌI kiểu "Thống kê theo".

**Các hộp báo cáo khác (rà cùng đợt):** hộp "Sổ kế toán chi tiết quỹ tiền mặt" (`CashLedgerReportFilterViewModel`) đã đúng từ trước (sửa ngày → "Tùy chọn", bắt chọn ngày + ≥1 tài khoản) — không đổi. Hộp "Chọn tham số" của Tổng hợp tồn kho (`TongHopTonKhoViewModel`/`TongHopTonKhoParamsWindow`) cùng lỗi → đã sửa tương tự: sửa Từ/Đến thì Kỳ tự khớp hoặc "Tùy chọn", "Đồng ý" bắt Từ ≤ Đến và ≥1 kho (báo bằng MessageBox, giữ hộp mở). `DepositDeductionReportView` chỉ có ô Từ/Đến ngày, không có "Kỳ báo cáo" nên không áp dụng.

Test: `tests/DesktopLamour.Tests/Features/Sales/SalesOrderReportPeriodsTests.cs` (6 test cho `Match/Range`). Project test nhắm `net8.0-windows` nên chưa chạy được trên Mac — đã kiểm tra cùng logic bằng console app tạm, 7/7 đúng. Chưa kiểm tra giao diện trên UTM.


## Update — 2026-12-13: dòng tổng báo cáo bán hàng cuộn theo cột (khớp MISA)

**Lỗi:** ở "Sổ chi tiết bán hàng" và "Tổng hợp bán hàng", footer là 1 `Grid` đứng yên. Cuộn ngang lưới thì số tổng nằm dưới cột khác, và tổng của các cột ngoài mép phải không xem được.

**Sửa:** footer bọc trong `ScrollViewer` (`FooterScroll`, thanh cuộn ẩn); helper dùng chung `Shared/Helpers/DataGridFooterSync.Attach(grid, footer)` đồng bộ vị trí cuộn ngang, độ rộng cột và ẩn/hiện cột theo DataGrid.

- ColumnDefinitions của footer phải cùng thứ tự với `DataGrid.Columns` (độ rộng trong XAML chỉ là giá trị ban đầu).
- Kéo **đổi thứ tự** cột chưa được đồng bộ sang footer.
- "Số dòng = N" cuộn theo cùng dòng tổng.

Build WPF 0 lỗi/0 cảnh báo. Chưa kiểm tra giao diện trên Windows.

## Update — 2026-12-13: cột "Diễn giải" ở "Sổ chi tiết bán hàng" có ô lọc

Thêm `FilterLineDescription` (lọc contains trên Tên hàng, vì cột "Diễn giải" đang hiển thị Tên hàng). Lọc độc lập với ô "Tên hàng" (AND), được "Xóa điều kiện" reset, và áp dụng cho dòng tổng + In/Xuất khẩu như các ô lọc khác.

## Update — 2026-12-13: chỉnh mẫu in "Hóa đơn bán hàng"

`Views/SalesOrderPrintWindow.xaml.cs`:
- STT in 2 chữ số (`01`, `02`…).
- CK in `35%`, `40%` (bỏ `,00`; giữ phần lẻ nếu có).
- Bỏ cột "Thuế suất", cột "Tên sản phẩm" rộng hơn (104 → 228).
- Cuối bảng có 3 dòng: "Cộng tiền hàng" (`TotalAmount`), "Thuế suất GTGT" + "Tiền thuế GTGT" (`TotalTaxAmount`), "Tổng cộng tiền thanh toán". Luôn hiện đủ 3 dòng; nhiều mức thuế thì liệt kê hết, không có thuế thì ô thuế suất trống.
- Bỏ luôn cột "Tổng cộng" từng dòng (khớp mẫu MISA): chỉ còn 1 cột tiền "Thành tiền" (chưa thuế), số ở 3 dòng cuối thẳng dưới cột này; số thuế suất có đường chấm bên dưới.

## Update — 2026-12-13: dòng tổng màn danh sách chứng từ cuộn theo cột

"Chứng từ bán hàng" và "Chứng từ hàng bán bị trả lại" dùng chung `Shared/Helpers/DataGridFooterSync` như 2 báo cáo bán hàng: footer bọc trong `ScrollViewer` (`FooterScroll`), đi theo cuộn ngang và độ rộng cột của DataGrid. Thứ tự ColumnDefinitions của footer phải khớp `DataGrid.Columns`.

## Update — 2026-12-13: dòng tổng kẻ từng ô (khớp MISA)

`DataGridFooterSync` kẻ vạch dọc cho từng ô của dòng tổng, cùng màu đường kẻ của DataGrid. Áp dụng cho cả 4 màn dùng helper.

## Update — 2026-12-14: mẫu in hóa đơn bán hàng

- Nhãn cột "TÊN SẢN PHẨM" căn giữa (tên hàng bên dưới vẫn căn trái).
- Các dòng tổng chỉ còn tiếng Việt: "Cộng tiền hàng", "Thuế suất GTGT", "Tiền thuế GTGT", "Tổng cộng tiền thanh toán".
- Nhãn "GHI CHÚ ĐƠN HÀNG" in đậm.
- Dòng chữ ký nằm ngay dưới dòng ngày tháng.
- Số ở cột "THÀNH TIỀN" của từng dòng hàng căn phải, thẳng với số ở các dòng tổng.

## Fix — 2026-12-15: "Thêm dòng" tưởng như không chạy

Form nạp sẵn nhiều dòng trống, `AddLineCommand` lại thêm vào cuối danh sách nên dòng mới nằm ngoài màn hình. `DataGridLineContextMenuBehavior` giờ chèn dòng mới ngay dưới dòng đang chọn, chọn và cuộn tới nó; chuột phải vào ô nào thì chọn dòng đó. Áp dụng cho mọi form dùng behavior này.

## Update — 2026-12-15: CK 0% để trống

Mẫu in hóa đơn bán hàng không in "0%" ở cột CK (%) khi dòng không có chiết khấu (khớp MISA).

## Update — 2026-12-15: ghi chú hàng khuyến mại (khớp MISA)

- Đơn chỉ có hàng khuyến mại (mọi dòng `is_promotion`): dòng hàng chỉ in tên + SL, thêm 1 dòng cuối "(Hàng khuyến mại không thu tiền)", không STT/SL.
- Đơn vừa khuyến mại vừa có tiền: ghi chú đi kèm sau tên từng dòng khuyến mại, giữ thứ tự nhập.

## Fix — 2026-12-16: tổng thanh toán nhảy (…999) khi đang gõ Trừ cọc

Phím đầu tiên ở ô Thành tiền của dòng Trừ cọc bật `IsAmountManual`, property này không nằm trong danh sách hoãn tính tổng ở `SalesOrderViewModel.AttachLineHandlers` nên footer tính ngay với -1. Đã thêm vào danh sách hoãn; tổng chỉ đổi sau khi gõ xong.

## Fix — 2026-12-17: SL tồn trong popup chọn hàng không đổi sau khi Cất

Danh sách sản phẩm được cache (`IProductCacheStore`) và trước đây chỉ làm mới khi sửa sản phẩm. `StockChangeCacheInvalidationHandler` giờ xoá cache sau mọi request ghi vào `sales-orders`, `sales-returns`, `warehouse-receipts`; bấm Thêm hoặc mở lại chứng từ sẽ thấy SL tồn mới.

### 2026-12-18 — Sửa "Tên hàng" tự do để in hoá đơn (chỉ lúc in, không lưu)
- `SalesOrderLineItem.PrintName` (+ `DisplayProductName` = PrintName nếu có, không thì ProductName). Đổi sản phẩm (`SelectedProduct` setter) ⇒ PrintName reset.
- `SalesOrderWindow.xaml` cột Tên hàng: dòng ĐÃ có sản phẩm → double-click ra TextBox gõ tên tự do (Enter/rời ô để commit, `CommitPrintName` ở code-behind); dòng trống → vẫn combo chọn sản phẩm theo tên. Muốn đổi sản phẩm của dòng đã chọn dùng cột Mã hàng.
- `BuildPreviewOrderDto` map `ProductName = DisplayProductName` ⇒ chỉ ảnh hưởng in preview. `ToLineDto` dùng khi lưu KHÔNG đổi ⇒ BE không đổi, mở lại chứng từ về tên gốc (theo yêu cầu "chỉ dùng lúc in").

### 2026-12-21 — In hoá đơn dài: cắt nhiều tờ A5 (khớp MISA)
- `SalesOrderPrintWindow`: bỏ khung `Table` ngoài (cản ngắt trang), mỗi tờ = đầu trang công ty + header bảng + các dòng; tiêu đề/khách hàng chỉ tờ 1; tổng tiền/ghi chú/ngày/chữ ký chỉ tờ cuối; `BreakPageBefore` từ tờ 2.
- Số dòng mỗi tờ đo bằng `DynamicDocumentPaginator.PageCount` (không ước lượng theo số dòng nữa).
- Preview = `DocumentPageView` từng trang (đúng như tờ in); `NumberedPaginator` ghi "1/2" góc dưới phải khi ≥ 2 tờ.

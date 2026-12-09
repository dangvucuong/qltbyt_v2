"""Generate the Vietnamese role guide and append it to the general manual once."""

from pathlib import Path

from pypdf import PdfReader, PdfWriter
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import PageBreak, Paragraph, SimpleDocTemplate


DOCS = Path(__file__).resolve().parents[1] / "docs"
GUIDE = DOCS / "HUONG_DAN_PHAN_QUYEN.pdf"
MANUAL = DOCS / "HUONG_DAN_SU_DUNG_TOAN_HE_THONG.pdf"
CHAPTER = "Vai trò và quyền"


def build_guide(destination):
    fonts = Path("C:/Windows/Fonts")
    pdfmetrics.registerFont(TTFont("ArialVN", fonts / "arial.ttf"))
    pdfmetrics.registerFont(TTFont("ArialVNBold", fonts / "arialbd.ttf"))
    pdfmetrics.registerFontFamily("ArialVN", normal="ArialVN", bold="ArialVNBold")
    body = ParagraphStyle("Body", fontName="ArialVN", fontSize=11, leading=17,
                          spaceAfter=10, textColor=colors.HexColor("#26394d"))
    title = ParagraphStyle("Title", parent=body, fontName="ArialVNBold",
                           fontSize=26, leading=32, spaceAfter=16, textColor=colors.HexColor("#193b60"))
    heading = ParagraphStyle("Heading", parent=body, fontName="ArialVNBold",
                             fontSize=15, leading=20, spaceBefore=13, spaceAfter=7,
                             textColor=colors.HexColor("#176b94"), keepWithNext=True)
    story = []

    def add(text, style=body):
        story.append(Paragraph(text, style))

    add("Vai trò và quyền", title)
    add("Hướng dẫn dành cho quản trị hệ thống QLTBYT")
    add("1. Mở và xem vai trò", heading)
    add("Đăng nhập bằng tài khoản <b>Quản trị hệ thống</b> và mở <b>Vai trò và quyền</b> trên menu. "
        "Dùng ô tìm kiếm bên trái để tìm vai trò, rồi chọn vai trò cần xem. "
        "Bên phải hiển thị tên, trạng thái, số quyền và các nhóm quyền. Ô được đánh dấu là quyền đã cấp.")
    add("2. Tạo vai trò và chọn quyền", heading)
    add("<b>1.</b> Chọn <b>Tạo vai trò</b>. Nhập mã duy nhất, ví dụ XEM_THIET_BI, rồi nhập tên hiển thị và mô tả nếu cần.")
    add("<b>2.</b> Đánh dấu các quyền cần cấp trong từng nhóm. Nếu người dùng cần mở trang để sửa hoặc xuất, "
        "hãy cấp cả quyền xem phù hợp. Ví dụ, để tạo vai trò chỉ xem thiết bị, đánh dấu <b>Xem</b> trong nhóm <b>Thiết bị</b>.")
    add("<b>3.</b> Bấm <b>Lưu</b>. Mở vai trò vừa tạo để kiểm tra lại các ô đã chọn.")
    add("3. Chỉnh sửa hoặc ngừng dùng vai trò", heading)
    add("Chọn vai trò bên trái, bấm <b>Chỉnh sửa</b>, cập nhật tên, mô tả hoặc quyền rồi bấm <b>Lưu</b>. "
        "Thay đổi quyền áp dụng cho mọi tài khoản đang dùng vai trò đó.")
    add("Để vô hiệu hóa hoặc xóa vai trò đang có tài khoản sử dụng, chuyển các tài khoản sang vai trò khác trước. "
        "Vai trò <b>Quản trị hệ thống</b> luôn có toàn quyền và chỉ mở ở chế độ xem.")

    story.append(PageBreak())
    add("Gán vai trò và kiểm tra", title)
    add("4. Gán vai trò cho tài khoản", heading)
    add("<b>1.</b> Mở <b>Tài khoản</b>, chọn <b>Sửa</b> ở tài khoản cần gán hoặc tạo tài khoản mới.")
    add("<b>2.</b> Chọn một <b>Vai trò</b> và chọn <b>Khoa/phòng</b> được phân công. "
        "Vai trò quyết định thao tác. Khoa/phòng quyết định dữ liệu được truy cập trong các nghiệp vụ có giới hạn theo khoa.")
    add("<b>3.</b> Kiểm tra thông tin rồi bấm <b>Lưu</b>. Xem cột <b>Vai trò</b> trong danh sách tài khoản để xác nhận.")
    add("5. Thử với tài khoản chỉ xem thiết bị", heading)
    add("Mở cửa sổ ẩn danh và đăng nhập bằng tài khoản thử. Vào <b>Thiết bị</b>, kiểm tra thấy thiết bị thuộc khoa được phân công. "
        "Các thao tác sửa, xóa và xuất cần quyền riêng. Quản trị có thể xem lại thay đổi trong <b>Nhật ký hệ thống</b>.")
    add("6. Xử lý tình huống thường gặp", heading)
    add("<b>Không thấy mục trên menu.</b> Kiểm tra vai trò có quyền xem nhóm chức năng đó và tài khoản đã được gán đúng vai trò.")
    add("<b>Mở được trang nhưng thiếu thiết bị.</b> Kiểm tra khoa/phòng được phân công và bộ lọc đang áp dụng.")
    add("<b>Phiên đang mở báo không có quyền.</b> Quyền đã thu hồi có hiệu lực từ yêu cầu API tiếp theo. "
        "Tải lại trang để cập nhật giao diện, rồi kiểm tra quyền trước khi thử lại.")

    def footer(canvas, doc):
        canvas.setStrokeColor(colors.HexColor("#dce5ef"))
        canvas.line(48, 48, A4[0] - 48, 48)
        canvas.setFont("ArialVN", 9)
        canvas.setFillColor(colors.HexColor("#52677b"))
        canvas.drawString(48, 32, "QLTBYT · Hướng dẫn quản trị")
        canvas.drawRightString(A4[0] - 48, 32, f"Phân quyền · {doc.page}")

    SimpleDocTemplate(str(destination), pagesize=A4, leftMargin=48, rightMargin=48,
                      topMargin=52, bottomMargin=62, title="QLTBYT - Hướng dẫn phân quyền").build(
        story, onFirstPage=footer, onLaterPages=footer)


def main():
    build_guide(GUIDE)
    reader = PdfReader(MANUAL)
    if any(getattr(entry, "title", None) == CHAPTER for entry in reader.outline):
        print("The general manual already contains the role chapter.")
        return
    writer = PdfWriter(clone_from=reader)
    first_page = len(writer.pages)
    writer.append(GUIDE, outline_item=CHAPTER, import_outline=False)
    staged = MANUAL.with_suffix(".pending.pdf")
    writer.write(staged)
    result = PdfReader(staged)
    guide = PdfReader(GUIDE)
    assert len(result.pages) == first_page + len(guide.pages)
    assert CHAPTER in result.pages[first_page].extract_text()
    assert all(result.pages[i].extract_text() == reader.pages[i].extract_text() for i in range(first_page))
    staged.replace(MANUAL)
    print(f"Standalone: {len(guide.pages)} pages. General manual: {len(result.pages)} pages.")


if __name__ == "__main__":
    main()

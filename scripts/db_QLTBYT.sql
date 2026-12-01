-- Schema của database đang chạy trên máy này.
-- Không gồm dữ liệu, mật khẩu, hay đường dẫn file vật lý.
-- Database: db_QLTBYT
-- Ngày xuất: 2026-12-01 00:39
USE [db_QLTBYT]
GO
/****** Object:  Table [dbo].[Country]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
SET ANSI_PADDING ON
GO
CREATE TABLE [dbo].[Country](
	[CountryID] [int] NOT NULL,
	[CountryName] [varchar](50) COLLATE Latin1_General_CI_AS NULL,
	[TwoCharCountryCode] [char](2) COLLATE Latin1_General_CI_AS NULL,
	[ThreeCharCountryCode] [char](3) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_Country] PRIMARY KEY CLUSTERED 
(
	[CountryID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
SET ANSI_PADDING OFF
GO
/****** Object:  Table [dbo].[DanhmucDV]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DanhmucDV](
	[MaloaiDV] [int] IDENTITY(1,1) NOT NULL,
	[TenloaiDV] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_DanhmucDV] PRIMARY KEY CLUSTERED 
(
	[MaloaiDV] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DanhmucHoso]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DanhmucHoso](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[LinkHS] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Tenhienthi] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_DanhmucHoso] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DanhmucLoaiNS]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DanhmucLoaiNS](
	[MaloaiNS] [int] IDENTITY(1,1) NOT NULL,
	[TenloaiNS] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_DanhmucLoaiNS] PRIMARY KEY CLUSTERED 
(
	[MaloaiNS] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMdonvitinh]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMdonvitinh](
	[ID] [int] NOT NULL,
	[dvt] [nvarchar](20) COLLATE Latin1_General_CI_AS NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMkho]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMkho](
	[ID] [int] NOT NULL,
	[Tenkho] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMLoaiTB]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMLoaiTB](
	[MaloaiTB] [int] IDENTITY(1,1) NOT NULL,
	[TenloaiTB] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_DMLoaiTB] PRIMARY KEY CLUSTERED 
(
	[MaloaiTB] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMloaithuocvattu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMloaithuocvattu](
	[ID] [int] NOT NULL,
	[Tenloai] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMTacvu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMTacvu](
	[Matacvu] [int] IDENTITY(1,1) NOT NULL,
	[Tentacvu] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_DMTacvu] PRIMARY KEY CLUSTERED 
(
	[Matacvu] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMthuocvattu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMthuocvattu](
	[ID] [int] NOT NULL,
	[Hanghoa] [nvarchar](200) COLLATE Latin1_General_CI_AS NULL,
	[Mahanghoa] [nvarchar](20) COLLATE Latin1_General_CI_AS NULL,
	[Hoatchat] [nvarchar](100) COLLATE Latin1_General_CI_AS NULL,
	[Hamluong] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[IDloai] [int] NULL,
	[Ngaygio] [datetime] NULL,
	[UserID] [int] NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[DMTrangthai]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DMTrangthai](
	[MaTrangthai] [int] NOT NULL,
	[TenTrangthai] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_DMTrangthai] PRIMARY KEY CLUSTERED 
(
	[MaTrangthai] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[EventKeyword]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[EventKeyword](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Keyword] [nchar](50) COLLATE Latin1_General_CI_AS NOT NULL,
 CONSTRAINT [PK_EventKeyword] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Goithau]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Goithau](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[idGoithau] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Tengoithau] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Tinhtrang] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Donvitrungthau] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[MST] [nvarchar](200) COLLATE Latin1_General_CI_AS NULL,
	[SoHD] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Giatri] [float] NULL,
 CONSTRAINT [PK_Goithau] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

GO
/****** Object:  Table [dbo].[InputByDate]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[InputByDate](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[MaTB] [nchar](50) COLLATE Latin1_General_CI_AS NOT NULL,
	[Sogio] [int] NULL,
	[Soca] [int] NULL,
	[InputDate] [date] NOT NULL,
	[Taikhoan] [int] NULL,
 CONSTRAINT [PK_InputByDate] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[LogHethong]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[LogHethong](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Taikhoan] [int] NULL,
	[Noidung] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Thoigian] [datetime] NULL,
	[MaTB] [int] NULL,
 CONSTRAINT [PK_LogHethong] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

GO
/****** Object:  Table [dbo].[LogThietbi]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[LogThietbi](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[MaTB] [int] NULL,
	[Loai] [int] NULL,
	[Noidung] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[NoidungXuly] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Ngaygio] [datetime] NULL,
	[NguoiQL] [int] NULL,
	[Taikhoan] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Trangthai] [int] NULL,
	[Chiphi] [float] NULL,
	[Keyword] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Idbatdau] [int] NULL,
 CONSTRAINT [PK_LogThietbi] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Nhacungcap]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Nhacungcap](
	[ID] [int] NOT NULL,
	[Thongtin] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[MST] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Nhapthuocvattu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Nhapthuocvattu](
	[ID] [int] NOT NULL,
	[IDhanghoa] [int] NOT NULL,
	[IDsolo] [int] NULL,
	[IDkho] [int] NULL,
	[Hansudung] [date] NULL,
	[IDdvt] [int] NULL,
	[SLnhap] [int] NULL,
	[Dongia] [int] NULL,
	[Hoadon] [nvarchar](1) COLLATE Latin1_General_CI_AS NULL,
	[IDnguoinhap] [int] NULL,
	[Ngaygio] [datetime] NULL,
	[SLtonkho] [int] NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[QuanlyDV]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[QuanlyDV](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Tendonvi] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Masothue] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Diachi] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Dienthoai] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Email] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Nguoichiutrachnhiem] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MaLoai] [int] NULL,
 CONSTRAINT [PK_QuanlyDV] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Quanlyfile]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Quanlyfile](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Path] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Mota] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[idTB] [int] NULL,
	[Ngaythang] [date] NULL,
 CONSTRAINT [PK_Quanlyfile] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[QuanlyMa]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[QuanlyMa](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[IDTB] [int] NULL,
	[QRCODE] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[NFC] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[IDNguoiSD] [int] NULL,
 CONSTRAINT [PK_QuanlyMa] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[QuanlyNhansu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[QuanlyNhansu](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Hoten] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[SoCMND] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Dienthoai] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Email] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MaDV] [int] NULL,
	[LoaiNhansu] [int] NULL,
	[IDTaikhoan] [int] NULL,
 CONSTRAINT [PK_QuanlyNhansu] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Quanlythietbi]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Quanlythietbi](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[MaTB] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MaKT] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Madinhdanh] [nvarchar](100) COLLATE Latin1_General_CI_AS NULL,
	[TenTB] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Loai] [int] NULL,
	[Kyhieu] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Serial] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[ThongsoKT] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Ngaytiepnhan] [datetime] NULL,
	[Donvibaotri] [int] NULL,
	[Donvibangiao] [int] NULL,
	[Donvisudung] [int] NULL,
	[Nguoiquanly] [int] NULL,
	[Thoigianbh] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[HangSX] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[NuocSX] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[NamSX] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Vattudikem] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[MocTGBH] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MocTGBT] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MocTGHieuchuan] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MocTGKiemdinh] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Trangthai] [int] NULL,
	[Tinhtrang] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[IDHoso] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Ngaycapnhat] [datetime] NULL,
	[idGoithau] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Soluong] [float] NULL,
	[Dongia] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Thanhtien] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Ghichu] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[NDXuly] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[ChiphiXuly] [float] NULL,
	[Phanloai] [nvarchar](20) COLLATE Latin1_General_CI_AS NULL,
	[Phannhom] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Nguonmuasam] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Thoigianduavaosd] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Donvicungcap] [int] NULL,
	[SoTTMua] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Tenviettat] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Thietbichinh] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Trangthaisua] [nchar](10) COLLATE Latin1_General_CI_AS NULL,
	[Taikhoancapnhat] [int] NULL,
	[stt_bbbg] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[dvt] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Hankiemdinh] [date] NULL,
 CONSTRAINT [PK_Thongtinchung] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Quanlyvattu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Quanlyvattu](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Tenvattu] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Donvitinh] [nvarchar](100) COLLATE Latin1_General_CI_AS NULL,
	[Soluong] [int] NULL,
	[MaTB] [int] NULL,
 CONSTRAINT [PK_Quanlyvattu] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Solothuocvattu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Solothuocvattu](
	[ID] [int] NOT NULL,
	[Solo] [nvarchar](100) COLLATE Latin1_General_CI_AS NULL,
	[IDnhacungcap] [int] NULL,
	[Ngaygio] [datetime] NULL,
	[IDnguoinhap] [int] NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Taikhoan]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Taikhoan](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Tendangnhap] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Matkhau] [nvarchar](200) COLLATE Latin1_General_CI_AS NULL,
	[Admin] [int] NULL,
	[Hoten] [nvarchar](200) COLLATE Latin1_General_CI_AS NULL,
	[Dienthoai] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Email] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[RegID] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[LoaiTK] [int] NULL,
	[MaDV] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_Taikhoan] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Thongbao]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Thongbao](
	[ID] [int] NOT NULL,
	[Noidung] [nchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Ngaygio] [datetime] NULL,
	[Nguoitao] [nchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Trangthai] [int] NULL,
	[Tieude] [nchar](100) COLLATE Latin1_General_CI_AS NULL
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Thongbaostatus]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Thongbaostatus](
	[ID] [int] NOT NULL,
	[IDthongbao] [int] NULL,
	[IDuser] [int] NULL,
	[read_status] [int] NULL,
 CONSTRAINT [PK_Thongbaostatus] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]

GO
/****** Object:  Table [dbo].[ThongtinHS]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ThongtinHS](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Magiaykiemdinh] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Magiaynhapkhau] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Thoihangiaynhapkhau] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Magiayphepluuhanh] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Thoihangiayphepluuhanh] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MagiayCO] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[XuatxuCO] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MaCQ] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[NamsxCQ] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MatokhaiHQ] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Packinglist] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[Mavandon] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MaInvoiceNK] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MahoadonBH] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[FileHS] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Thongtingoithau] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[GiacoVAT] [float] NULL,
	[GiatruVAT] [float] NULL,
	[Thongtinkhauhao] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
	[Nguonvon] [nvarchar](50) COLLATE Latin1_General_CI_AS NULL,
	[MaThietbi] [nvarchar](max) COLLATE Latin1_General_CI_AS NULL,
 CONSTRAINT [PK_ThongtinHS\] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]

GO
/****** Object:  Table [dbo].[Xuatthuocvattu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Xuatthuocvattu](
	[ID] [int] NOT NULL,
	[IDnhap] [int] NOT NULL,
	[SLxuat] [int] NULL,
	[IDchidinh] [int] NULL,
	[Ghichu] [nvarchar](500) COLLATE Latin1_General_CI_AS NULL,
	[Dongia] [int] NULL,
	[Hoadon] [nvarchar](1) COLLATE Latin1_General_CI_AS NULL,
	[Ngaygio] [datetime] NULL,
	[IDnguoinhap] [int] NULL
) ON [PRIMARY]

GO
/****** Object:  View [dbo].[v_report]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_report]
AS
SELECT     dbo.Quanlythietbi.ID, dbo.Quanlythietbi.MaTB, dbo.Quanlythietbi.TenTB, dbo.Quanlythietbi.Loai, dbo.Quanlythietbi.Kyhieu, dbo.Quanlythietbi.Serial, dbo.Quanlythietbi.ThongsoKT, 
                      dbo.Quanlythietbi.Ngaytiepnhan, dbo.Quanlythietbi.Donvibangiao, dbo.Quanlythietbi.Donvisudung, dbo.Quanlythietbi.Nguoiquanly, dbo.Quanlythietbi.Thoigianbh, dbo.Quanlythietbi.HangSX, 
                      dbo.Quanlythietbi.NuocSX, dbo.Quanlythietbi.NamSX, dbo.Quanlythietbi.Vattudikem, dbo.Quanlythietbi.MocTGBH, dbo.Quanlythietbi.MocTGBT, dbo.Quanlythietbi.MocTGHieuchuan, 
                      dbo.Quanlythietbi.MocTGKiemdinh, dbo.Quanlythietbi.Trangthai, dbo.Quanlythietbi.IDHoso, dbo.Quanlythietbi.Ngaycapnhat, dbo.Quanlythietbi.idGoithau, dbo.Quanlythietbi.Soluong, 
                      dbo.Quanlythietbi.Dongia, dbo.Quanlythietbi.Thanhtien, dbo.Quanlythietbi.Ghichu, dbo.Quanlythietbi.NDXuly, dbo.Quanlythietbi.ChiphiXuly, dbo.Quanlythietbi.Phanloai, 
                      dbo.DMLoaiTB.TenloaiTB
FROM         dbo.Quanlythietbi LEFT OUTER JOIN
                      dbo.DMLoaiTB ON dbo.Quanlythietbi.Loai = dbo.DMLoaiTB.MaloaiTB

GO
/****** Object:  View [dbo].[v_report1]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_report1]
AS
SELECT     dbo.v_report.ID, dbo.v_report.MaTB, dbo.v_report.TenTB, dbo.v_report.Loai, dbo.v_report.Kyhieu, dbo.v_report.Serial, dbo.v_report.ThongsoKT, dbo.v_report.Ngaytiepnhan, 
                      dbo.v_report.Donvibangiao, dbo.v_report.Donvisudung, dbo.v_report.Nguoiquanly, dbo.v_report.Thoigianbh, dbo.v_report.HangSX, dbo.v_report.NuocSX, dbo.v_report.NamSX, 
                      dbo.v_report.Vattudikem, dbo.v_report.MocTGBH, dbo.v_report.MocTGBT, dbo.v_report.MocTGHieuchuan, dbo.v_report.MocTGKiemdinh, dbo.v_report.Trangthai, dbo.v_report.IDHoso, 
                      dbo.v_report.Ngaycapnhat, dbo.v_report.idGoithau, dbo.v_report.Soluong, dbo.v_report.Dongia, dbo.v_report.Thanhtien, dbo.v_report.Ghichu, dbo.v_report.NDXuly, dbo.v_report.ChiphiXuly, 
                      dbo.v_report.Phanloai, dbo.v_report.TenloaiTB, dbo.QuanlyDV.Tendonvi
FROM         dbo.v_report LEFT OUTER JOIN
                      dbo.QuanlyDV ON dbo.v_report.Donvisudung = dbo.QuanlyDV.ID

GO
/****** Object:  View [dbo].[v_Logthietbi]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_Logthietbi]
AS
SELECT     dbo.LogThietbi.ID, dbo.LogThietbi.MaTB, dbo.LogThietbi.Loai, dbo.LogThietbi.Ngaygio, dbo.LogThietbi.Taikhoan, dbo.LogThietbi.Trangthai, dbo.LogThietbi.NguoiQL, dbo.Quanlythietbi.Donvisudung, 
                      dbo.Quanlythietbi.Nguoiquanly, dbo.Quanlythietbi.Serial, dbo.LogThietbi.Chiphi, dbo.LogThietbi.Noidung
FROM         dbo.LogThietbi INNER JOIN
                      dbo.Quanlythietbi ON dbo.LogThietbi.MaTB = dbo.Quanlythietbi.ID

GO
/****** Object:  View [dbo].[v_PushNhansu]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_PushNhansu]
AS
SELECT     Tendangnhap, RegID, ID, LoaiTK, Email, Dienthoai, Hoten
FROM         dbo.Taikhoan

GO
/****** Object:  View [dbo].[v_Thietbi]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_Thietbi]
AS
SELECT     dbo.Quanlythietbi.ID, dbo.Quanlythietbi.MaTB, dbo.Quanlythietbi.TenTB, dbo.Quanlythietbi.Loai, dbo.Quanlythietbi.Kyhieu, dbo.Quanlythietbi.Serial, dbo.Quanlythietbi.ThongsoKT, 
                      dbo.Quanlythietbi.Ngaytiepnhan, dbo.Quanlythietbi.Donvibangiao, dbo.Quanlythietbi.Donvisudung, dbo.Quanlythietbi.Nguoiquanly, dbo.Quanlythietbi.Thoigianbh, dbo.Quanlythietbi.HangSX, 
                      dbo.Quanlythietbi.NuocSX, dbo.Quanlythietbi.NamSX, dbo.Quanlythietbi.Vattudikem, dbo.Quanlythietbi.MocTGBH, dbo.Quanlythietbi.MocTGBT, dbo.Quanlythietbi.MocTGHieuchuan, 
                      dbo.Quanlythietbi.MocTGKiemdinh, dbo.Quanlythietbi.Trangthai, dbo.Quanlythietbi.IDHoso, dbo.Quanlythietbi.Ngaycapnhat, dbo.Quanlythietbi.idGoithau, dbo.Quanlythietbi.Soluong, 
                      dbo.Quanlythietbi.Dongia, dbo.Quanlythietbi.Thanhtien, dbo.Quanlythietbi.Ghichu, dbo.Quanlythietbi.NDXuly, dbo.Quanlythietbi.ChiphiXuly, dbo.Quanlythietbi.Phanloai, dbo.QuanlyMa.QRCODE, 
                      dbo.QuanlyMa.NFC, dbo.Quanlythietbi.Madinhdanh
FROM         dbo.Quanlythietbi FULL OUTER JOIN
                      dbo.QuanlyMa ON dbo.Quanlythietbi.ID = dbo.QuanlyMa.IDTB

GO
/****** Object:  View [dbo].[v_Thongbao]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_Thongbao]
AS
SELECT dbo.Thongbao.ID, dbo.Thongbao.Noidung, dbo.Taikhoan.Hoten, dbo.Thongbao.Ngaygio, dbo.Taikhoan.Tendangnhap, dbo.Thongbao.Nguoitao, dbo.Thongbao.Trangthai
FROM  dbo.Thongbao INNER JOIN
         dbo.Taikhoan ON dbo.Thongbao.Nguoitao = dbo.Taikhoan.ID

GO
/****** Object:  View [dbo].[v_userthongbao]    Script Date: 12/1/2026 12:39:55 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE VIEW [dbo].[v_userthongbao]
AS
SELECT dbo.Thongbaostatus.IDthongbao, dbo.Thongbaostatus.IDuser, dbo.Thongbaostatus.read_status, dbo.Thongbao.Noidung, dbo.Thongbao.Ngaygio, dbo.Thongbao.Nguoitao, dbo.Thongbao.Tieude, dbo.Thongbaostatus.ID, dbo.Taikhoan.Hoten
FROM  dbo.Thongbaostatus INNER JOIN
         dbo.Thongbao ON dbo.Thongbaostatus.IDthongbao = dbo.Thongbao.ID INNER JOIN
         dbo.Taikhoan ON dbo.Thongbao.Nguoitao = dbo.Taikhoan.ID

GO
ALTER TABLE [dbo].[LogThietbi] ADD  CONSTRAINT [DF_LogThietbi_Trangthai]  DEFAULT ((1)) FOR [Trangthai]
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'1-BAOHONG; 2-DE NGHI KIEM TRA; 3-YEU CAU KHAC' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'TABLE',@level1name=N'LogThietbi', @level2type=N'COLUMN',@level2name=N'Loai'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'1- bao hong; 2- de nghi kiem tra; 3- yeu cau khac;4- chuyen giao tbyt' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'TABLE',@level1name=N'LogThietbi', @level2type=N'COLUMN',@level2name=N'Noidung'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'TABLE',@level1name=N'Quanlythietbi', @level2type=N'COLUMN',@level2name=N'Trangthai'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "LogThietbi"
            Begin Extent = 
               Top = 6
               Left = 38
               Bottom = 136
               Right = 208
            End
            DisplayFlags = 280
            TopColumn = 2
         End
         Begin Table = "Quanlythietbi"
            Begin Extent = 
               Top = 6
               Left = 246
               Bottom = 136
               Right = 431
            End
            DisplayFlags = 280
            TopColumn = 25
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 14
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Logthietbi'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=1 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Logthietbi'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "Taikhoan"
            Begin Extent = 
               Top = 6
               Left = 38
               Bottom = 232
               Right = 198
            End
            DisplayFlags = 280
            TopColumn = 0
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 11
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 3765
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_PushNhansu'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=1 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_PushNhansu'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "Quanlythietbi"
            Begin Extent = 
               Top = 19
               Left = 51
               Bottom = 332
               Right = 222
            End
            DisplayFlags = 280
            TopColumn = 2
         End
         Begin Table = "DMLoaiTB"
            Begin Extent = 
               Top = 80
               Left = 325
               Bottom = 303
               Right = 485
            End
            DisplayFlags = 280
            TopColumn = 0
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 34
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or =' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_report'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane2', @value=N' 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_report'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=2 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_report'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "v_report"
            Begin Extent = 
               Top = 6
               Left = 38
               Bottom = 236
               Right = 209
            End
            DisplayFlags = 280
            TopColumn = 4
         End
         Begin Table = "QuanlyDV"
            Begin Extent = 
               Top = 6
               Left = 247
               Bottom = 212
               Right = 435
            End
            DisplayFlags = 280
            TopColumn = 0
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 9
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_report1'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=1 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_report1'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "Quanlythietbi"
            Begin Extent = 
               Top = 27
               Left = 599
               Bottom = 304
               Right = 770
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "QuanlyMa"
            Begin Extent = 
               Top = 59
               Left = 963
               Bottom = 179
               Right = 1123
            End
            DisplayFlags = 280
            TopColumn = 0
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 35
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Fil' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Thietbi'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane2', @value=N'ter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Thietbi'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=2 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Thietbi'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[26] 4[34] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "Thongbao"
            Begin Extent = 
               Top = 12
               Left = 76
               Bottom = 259
               Right = 351
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "Taikhoan"
            Begin Extent = 
               Top = 12
               Left = 427
               Bottom = 259
               Right = 702
            End
            DisplayFlags = 280
            TopColumn = 0
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Thongbao'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=1 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_Thongbao'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPane1', @value=N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "Thongbaostatus"
            Begin Extent = 
               Top = 37
               Left = 15
               Bottom = 358
               Right = 293
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "Thongbao"
            Begin Extent = 
               Top = 23
               Left = 402
               Bottom = 363
               Right = 697
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "Taikhoan"
            Begin Extent = 
               Top = 12
               Left = 798
               Bottom = 259
               Right = 1073
            End
            DisplayFlags = 280
            TopColumn = 1
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
' , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_userthongbao'
GO
EXEC sys.sp_addextendedproperty @name=N'MS_DiagramPaneCount', @value=1 , @level0type=N'SCHEMA',@level0name=N'dbo', @level1type=N'VIEW',@level1name=N'v_userthongbao'
GO

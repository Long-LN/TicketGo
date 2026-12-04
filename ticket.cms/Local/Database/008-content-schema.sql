USE ticket_local;
CREATE TABLE IF NOT EXISTS LocalContentMutex(ID INT PRIMARY KEY) ENGINE=InnoDB;
INSERT IGNORE INTO LocalContentMutex VALUES(1);
CREATE TABLE IF NOT EXISTS AboutContent
(
    ContentID INT PRIMARY KEY,
    ContentHTML MEDIUMTEXT NOT NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS StaffMembers
(
    StaffID INT AUTO_INCREMENT PRIMARY KEY,
    FullName VARCHAR(100) NOT NULL,
    Title VARCHAR(100) NOT NULL,
    DisplayOrder INT NOT NULL,
    AvatarUrl VARCHAR(500) NULL,
    Description VARCHAR(2000) NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    KEY IX_Staff_Visible (IsDeleted, Status, DisplayOrder)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Sponsors
(
    SponsorID INT AUTO_INCREMENT PRIMARY KEY,
    SponsorName VARCHAR(200) NOT NULL,
    LogoUrl VARCHAR(500) NULL,
    DisplayOrder INT NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    KEY IX_Sponsors_Visible (IsDeleted, Status, DisplayOrder)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS SitePartners
(
    PartnerID INT AUTO_INCREMENT PRIMARY KEY,
    PartnerName VARCHAR(200) NOT NULL,
    LogoUrl VARCHAR(500) NULL,
    WebsiteUrl VARCHAR(500) NULL,
    DisplayOrder INT NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    KEY IX_Partners_Visible (IsDeleted, Status, DisplayOrder)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS BusinessSectors
(
    SectorId INT AUTO_INCREMENT PRIMARY KEY,
    Position INT NULL,
    Icon VARCHAR(255) NULL,
    Title VARCHAR(200) NOT NULL,
    Description TEXT NULL,
    LinkCta VARCHAR(500) NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedDate DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedDate DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    KEY IX_Sectors_Visible (IsDeleted, Status, Position)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS SiteCapabilities
(
    CapabilityId INT AUTO_INCREMENT PRIMARY KEY,
    Position INT NULL,
    Icon VARCHAR(255) NULL,
    Title VARCHAR(200) NOT NULL,
    Description TEXT NULL,
    LinkCta VARCHAR(500) NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedDate DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedDate DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    KEY IX_Capabilities_Visible (IsDeleted, Status, Position)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS SiteServices
(
    ServiceId INT AUTO_INCREMENT PRIMARY KEY,
    Position INT NULL,
    Icon VARCHAR(255) NULL,
    Title VARCHAR(200) NOT NULL,
    Description TEXT NULL,
    Content TEXT NULL,
    DetailContent MEDIUMTEXT NULL,
    LinkCta VARCHAR(500) NULL,
    Hotline VARCHAR(30) NULL,
    Zalo VARCHAR(30) NULL,
    HasRegister BOOLEAN NOT NULL DEFAULT FALSE,
    ActionType VARCHAR(50) NOT NULL DEFAULT 'CONSULT_FORM',
    Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedDate DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedDate DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    KEY IX_Services_Visible (IsDeleted, Status, Position)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS BannerCategories
(
    CategoryID INT AUTO_INCREMENT PRIMARY KEY,
    CategoryCode VARCHAR(50) NOT NULL,
    CategoryName VARCHAR(100) NOT NULL,
    Icon VARCHAR(255) NULL,
    Description TEXT NULL,
    Status VARCHAR(10) NOT NULL DEFAULT 'ACTIVE',
    DisplayOrder INT NOT NULL DEFAULT 1,
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    UNIQUE KEY UX_BannerCategory_Code (CategoryCode)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Banners
(
    BannerID INT AUTO_INCREMENT PRIMARY KEY,
    CategoryID INT NOT NULL,
    BannerName VARCHAR(200) NOT NULL,
    Title VARCHAR(255) NULL,
    Slogan VARCHAR(255) NULL,
    Description TEXT NULL,
    ButtonText VARCHAR(100) NULL,
    ButtonUrl VARCHAR(1000) NULL,
    BannerShape VARCHAR(500) NULL,
    PatternImageUrl VARCHAR(500) NULL,
    BannerType VARCHAR(20) NOT NULL,
    Position INT NOT NULL,
    ImageUrl VARCHAR(500) NULL,
    VideoUrl VARCHAR(500) NULL,
    RedirectUrl VARCHAR(2000) NULL,
    Status VARCHAR(10) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    CONSTRAINT FK_Banners_Category FOREIGN KEY (CategoryID) REFERENCES BannerCategories(CategoryID),
    KEY IX_Banners_Visible (CategoryID, IsDeleted, Status, Position)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS NewsCategories
(
    CategoryID INT AUTO_INCREMENT PRIMARY KEY,
    CategoryName VARCHAR(200) NOT NULL,
    Slug VARCHAR(200) NULL,
    SubTags VARCHAR(500) NULL,
    IsProtect BOOLEAN NOT NULL DEFAULT FALSE,
    Status VARCHAR(10) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    UNIQUE KEY UX_NewsCategory_Name (CategoryName),
    UNIQUE KEY UX_NewsCategory_Slug (Slug)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS NewsArticles
(
    ArticleID INT AUTO_INCREMENT PRIMARY KEY,
    CategoryID INT NULL,
    SubTag VARCHAR(100) NULL,
    Title VARCHAR(300) NOT NULL,
    Description VARCHAR(500) NULL,
    ThumbnailUrl VARCHAR(500) NULL,
    ContentHTML MEDIUMTEXT NULL,
    PublishedAt DATETIME NULL,
    Slug VARCHAR(300) NULL,
    SeoTitle VARCHAR(160) NULL,
    SeoDescription VARCHAR(300) NULL,
    SeoKeyword VARCHAR(500) NULL,
    SeoImage VARCHAR(500) NULL,
    ViewCount BIGINT NOT NULL DEFAULT 0,
    Status VARCHAR(10) NOT NULL DEFAULT 'ACTIVE',
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    CreatedBy VARCHAR(50) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    CONSTRAINT FK_NewsArticles_Category FOREIGN KEY (CategoryID) REFERENCES NewsCategories(CategoryID),
    UNIQUE KEY UX_NewsArticles_Slug (Slug),
    KEY IX_NewsArticles_Public (CategoryID, IsDeleted, Status, PublishedAt, ArticleID)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Contacts
(
    ContactID INT AUTO_INCREMENT PRIMARY KEY,
    ContactType VARCHAR(20) NOT NULL,
    Representative VARCHAR(100) NULL,
    Phone VARCHAR(100) NULL,
    Fax VARCHAR(20) NULL,
    Email VARCHAR(100) NULL,
    Address VARCHAR(255) NULL,
    LinkGMap VARCHAR(2000) NULL,
    UpdatedAt DATETIME(6) NULL,
    UpdatedBy VARCHAR(50) NULL,
    UNIQUE KEY UX_Contacts_Type (ContactType)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ContactSubmissions
(
    SubmissionId BIGINT AUTO_INCREMENT PRIMARY KEY,
    FullName VARCHAR(100) NOT NULL,
    PhoneNumber VARCHAR(20) NOT NULL,
    Email VARCHAR(100) NOT NULL,
    FormType VARCHAR(50) NOT NULL,
    InterestedProject VARCHAR(255) NULL,
    InterestedCourse VARCHAR(255) NULL,
    AppliedPosition VARCHAR(255) NULL,
    CvFileUrl VARCHAR(500) NULL,
    Message TEXT NULL,
    IpAddress VARCHAR(45) NULL,
    Status VARCHAR(30) NOT NULL DEFAULT 'PENDING',
    AdminNote VARCHAR(500) NULL,
    ContactedAt DATETIME(6) NULL,
    ContactedBy VARCHAR(50) NULL,
    CreatedDate DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    UpdatedBy VARCHAR(50) NULL,
    IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
    KEY IX_Submissions_Filter (IsDeleted, Status, FormType, CreatedDate)
) ENGINE=InnoDB;

CREATE OR REPLACE VIEW LocalBannerRows AS
SELECT banners.*, categories.CategoryCode FROM Banners banners JOIN BannerCategories categories ON categories.CategoryID = banners.CategoryID;
CREATE OR REPLACE VIEW LocalNewsCategoryRows AS
SELECT categories.*, categories.Status AS StatusCode, IF(categories.Status='ACTIVE', 'Hiển thị', 'Ẩn') AS StatusName,
    (SELECT COUNT(*) FROM NewsArticles articles WHERE articles.CategoryID=categories.CategoryID AND NOT articles.IsDeleted) AS ArticleCount
FROM NewsCategories categories;
CREATE OR REPLACE VIEW LocalNewsArticleRows AS
SELECT articles.*, COALESCE(categories.CategoryName, '') AS CategoryName, articles.Status AS StatusCode,
    IF(articles.Status='ACTIVE', 'Hiển thị', 'Ẩn') AS StatusName
FROM NewsArticles articles LEFT JOIN NewsCategories categories ON categories.CategoryID=articles.CategoryID;
CREATE OR REPLACE VIEW LocalPublicNews AS
SELECT articles.*, categories.CategoryName FROM NewsArticles articles JOIN NewsCategories categories ON categories.CategoryID=articles.CategoryID
WHERE NOT articles.IsDeleted AND articles.Status='ACTIVE' AND articles.PublishedAt<=NOW() AND NOT categories.IsDeleted AND categories.Status='ACTIVE';
CREATE OR REPLACE VIEW LocalSubmissionRows AS
SELECT submissions.*, DATE_FORMAT(CreatedDate,'%Y-%m-%d %H:%i:%s') AS CreatedDateText,
    CASE FormType WHEN 'CONSULTING' THEN 'Tư vấn' WHEN 'TRAINING' THEN 'Đào tạo' ELSE 'Tuyển dụng' END AS FormTypeDisplay,
    CASE FormType WHEN 'CONSULTING' THEN InterestedProject WHEN 'TRAINING' THEN InterestedCourse ELSE AppliedPosition END AS ContentDetail,
    IF(Status='PENDING','Chưa liên hệ','Đã liên hệ') AS StatusDisplay
FROM ContactSubmissions submissions;

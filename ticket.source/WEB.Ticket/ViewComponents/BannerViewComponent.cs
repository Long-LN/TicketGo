using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Lib.Utils.Enum;
using WEB.Ticket.Helpers;
using WEB.Ticket.Models;

namespace WEB.Ticket.ViewComponents
{
    public sealed class BannerViewComponent : ViewComponent
    {
        private readonly IHomePageClient homePageClient;

        public BannerViewComponent(IHomePageClient homePageClient)
        {
            this.homePageClient = homePageClient;
        }

        public async Task<IViewComponentResult> InvokeAsync(string CategoryBanerCode, IReadOnlyList<BannerSlideModel>? homeSlides = null,
            string? detailTitle = null, string? detailImageUrl = null, IReadOnlyList<BannerSlideModel>? serviceSlides = null,
            bool homeBannersAvailable = true, string? detailMobileImageUrl = null)
        {
            IReadOnlyList<BannerSlideModel> slides;
            var showHomeFallbackDecoration = false;
            string? homeBannerMessage = null;

            switch (CategoryBanerCode)
            {
                case BannerCategoryCodes.Home:
                {
                    slides = homeSlides ?? [];
                    if (homeSlides == null)
                    {
                        DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>? response = null;
                        try
                        {
                            response = await homePageClient.GetActiveBanners();
                        }
                        catch (Exception ex)
                        {
                            NLogLogger.PublishException(ex);
                        }
                        homeBannersAvailable = response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data != null;
                        if (homeBannersAvailable)
                        {
                            slides = response!.Data!
                                .Where(banner => banner != null && (string.IsNullOrWhiteSpace(banner.BannerType)
                                    || string.Equals(banner.BannerType, "IMAGE", StringComparison.OrdinalIgnoreCase)))
                                .OrderBy(banner => banner.Position)
                                .Select(banner => new BannerSlideModel
                                {
                                    ImageUrl = Url.PublicContentUrl(banner.ImageUrl) ?? Url.Content("~/images/home/media-placeholder.svg"),
                                    AltText = string.IsNullOrWhiteSpace(banner.Title) ? "Banner Ticket" : banner.Title,
                                    Title = banner.Title,
                                    Slogan = banner.Slogan,
                                    Description = banner.Description,
                                    ButtonText = banner.ButtonText,
                                    ButtonUrl = Url.PublicContentUrl(banner.ButtonUrl),
                                    BannerShape = banner.BannerShape,
                                    PatternImageUrl = Url.PublicContentUrl(banner.PatternImageUrl),
                                    RedirectUrl = Url.PublicContentUrl(banner.RedirectUrl)
                                })
                                .ToList();
                        }
                    }

                    if (slides.Count == 0 && homeBannersAvailable)
                    {
                        return Content(string.Empty);
                    }

                    if (slides.Count == 0)
                    {
                        homeBannerMessage = "Chưa tải được banner. Vui lòng thử lại sau.";
                        slides = new List<BannerSlideModel>
                        {
                            new BannerSlideModel
                            {
                                ImageUrl = "~/images/home/media-placeholder.svg",
                                AltText = "Banner Ticket"
                            }
                        };
                    }

                    break;
                }
                case BannerCategoryCodes.About:
                {
                    var response = await homePageClient.GetActiveBannersByPage(new ClientRequest.CircusAPIs.HomePageGetActiveBannersByPage
                    {
                        PageCode = BannerCategoryCodes.About
                    });
                    slides = (response?.Data ?? new())
                        .Where(banner => !string.IsNullOrWhiteSpace(banner.ImageUrl))
                        .Select(banner => new BannerSlideModel
                        {
                            ImageUrl = banner.ImageUrl,
                            AltText = banner.BannerName ?? "Sân khấu nghệ thuật Ticket",
                            Title = banner.Title
                        })
                        .ToList();

                    if (slides.Count == 0)
                    {
                        slides = new List<BannerSlideModel>
                        {
                            new BannerSlideModel { ImageUrl = "~/images/about/f52e5.png", AltText = "Đoàn nghệ sĩ và các em nhỏ trên sân khấu Ticket" },
                            new BannerSlideModel { ImageUrl = "~/images/about/bd978.png", AltText = "Các nghệ sĩ trình diễn nhạc kịch" },
                            new BannerSlideModel { ImageUrl = "~/images/about/df7ad.png", AltText = "Chương trình nghệ thuật truyền thống do Ticket thực hiện" },
                            new BannerSlideModel { ImageUrl = "~/images/about/f170b.png", AltText = "Ca sĩ biểu diễn trên sân khấu Ticket" }
                        };
                    }

                    break;
                }
                case BannerCategoryCodes.ServiceSystem:
                {
                    slides = serviceSlides ?? [];
                    if (slides.Count == 0)
                    {
                        slides = new List<BannerSlideModel>
                        {
                            new BannerSlideModel { ImageUrl = "~/images/service-system/list-hero.jpg", MobileImageUrl = "~/images/service-system/mobile-list-hero.png", AltText = "Nghệ sĩ biểu diễn trên sân khấu" },
                            new BannerSlideModel { ImageUrl = "~/images/service-system/event.png", AltText = "Hội nghị và sự kiện do Ticket tổ chức" },
                            new BannerSlideModel { ImageUrl = "~/images/service-system/stage-rental.png", AltText = "Không gian sân khấu và sự kiện" },
                            new BannerSlideModel { ImageUrl = "~/images/service-system/media.png", AltText = "Dịch vụ truyền thông và media" }
                        };
                    }
                    break;
                }
                case BannerCategoryCodes.ShowIndex:
                {
                    var response = await homePageClient.GetActiveBannersByPage(new ClientRequest.CircusAPIs.HomePageGetActiveBannersByPage
                    {
                        PageCode = "ART_PRODUCTS"
                    });
                    slides = (response?.Data ?? new())
                        .Where(banner => !string.IsNullOrWhiteSpace(banner.ImageUrl))
                        .Select(banner => new BannerSlideModel
                        {
                            ImageUrl = banner.ImageUrl,
                            AltText = banner.BannerName ?? "Sản phẩm nghệ thuật Ticket",
                            Title = banner.Title
                        })
                        .ToList();

                    if (slides.Count == 0)
                    {
                        slides = new List<BannerSlideModel>
                        {
                            new BannerSlideModel { ImageUrl = "~/images/show/index-hero.png", AltText = "Cảnh biểu diễn Bầy chim thiên nga" },
                            new BannerSlideModel { ImageUrl = "~/images/show/details-hero.png", AltText = "Công chúa và những chú thiên nga trên sân khấu" }
                        };
                    }

                    break;
                }
                case BannerCategoryCodes.ShowDetails:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel
                        {
                            ImageUrl = Url.PublicContentUrl(detailImageUrl) ?? "~/images/home/media-placeholder.svg",
                            MobileImageUrl = Url.PublicContentUrl(detailMobileImageUrl) ?? Url.PublicContentUrl(detailImageUrl) ?? "~/images/show/mobile-details-hero.png",
                            AltText = detailTitle ?? "Chương trình nghệ thuật Ticket"
                        }
                    };
                    break;
                }
                case BannerCategoryCodes.InternalActivities:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = "~/images/internal-careers/internal-hero.png", MobileImageUrl = "~/images/internal-careers/mobile-internal-hero.png", AltText = "Ticket trong buổi lễ vinh danh" },
                        new BannerSlideModel { ImageUrl = "~/images/internal-careers/internal-feature.png", AltText = "Không gian Lễ hội tuyết trắng" },
                        new BannerSlideModel { ImageUrl = "~/images/internal-careers/internal-reading.png", AltText = "Buổi diễn đọc nhạc kịch tại Hàn Quốc" },
                        new BannerSlideModel { ImageUrl = "~/images/internal-careers/internal-launch.png", AltText = "Diễn viên biểu diễn vở Không gia đình" }
                    };
                    break;
                }
                case BannerCategoryCodes.Recruitment:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = "~/images/about/f52e5.png", MobileImageUrl = "~/images/internal-careers/article-photo-4.png", AltText = "Đoàn nghệ sĩ và khán giả trên sân khấu" },
                        new BannerSlideModel { ImageUrl = "~/images/about/bd978.png", AltText = "Các nghệ sĩ trình diễn nhạc kịch" },
                        new BannerSlideModel { ImageUrl = "~/images/about/df7ad.png", AltText = "Chương trình nghệ thuật truyền thống của Ticket" },
                        new BannerSlideModel { ImageUrl = "~/images/about/f170b.png", AltText = "Ca sĩ biểu diễn trên sân khấu Ticket" }
                    };
                    break;
                }
                case BannerCategoryCodes.InternalActivityDetails:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel
                        {
                            ImageUrl = Url.PublicContentUrl(detailImageUrl) ?? "~/images/internal-careers/internal-feature.png",
                            AltText = detailTitle ?? "Hoạt động nội bộ Ticket"
                        }
                    };
                    break;
                }
                case BannerCategoryCodes.RecruitmentDetails:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel
                        {
                            ImageUrl = Url.PublicContentUrl(detailImageUrl) ?? "~/images/internal-careers/recruitment-detail-hero.png",
                            AltText = detailTitle ?? "Không gian nghệ thuật Ticket"
                        }
                    };
                    break;
                }
                case BannerCategoryCodes.ApplicationResult:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = "~/images/internal-careers/article-photo-4.png", AltText = "Nghệ sĩ và khán giả trên sân khấu" }
                    };
                    break;
                }
                case BannerCategoryCodes.NewsIndex:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = "~/images/news/index-hero.png", MobileImageUrl = "~/images/internal-careers/mobile-internal-hero.png", AltText = "Các em nhỏ tham gia lễ hội tuyết trắng của Ticket" },
                        new BannerSlideModel { ImageUrl = "~/images/news/featured-winter.png", AltText = "Không gian Lễ hội tuyết trắng của Ticket" },
                        new BannerSlideModel { ImageUrl = "~/images/news/featured-reading.png", AltText = "Buổi diễn đọc nhạc kịch Ước mơ của em" },
                        new BannerSlideModel { ImageUrl = "~/images/news/review-show.png", AltText = "Khán giả trải nghiệm nhạc kịch Không gia đình" }
                    };
                    break;
                }
                case BannerCategoryCodes.NewsDetail:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = Url.PublicContentUrl(detailImageUrl) ?? "~/images/home/media-placeholder.svg", AltText = detailTitle ?? "Tin tức Ticket" }
                    };
                    break;
                }
                case BannerCategoryCodes.TicketLink:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = "~/images/ticket-link/mobile-hero.png", AltText = "Chi tiết vé Ticket" }
                    };
                    break;
                }
                case BannerCategoryCodes.AccountProfile:
                {
                    slides = new List<BannerSlideModel>
                    {
                        new BannerSlideModel { ImageUrl = "~/images/account-profile/hero.png", MobileImageUrl = "~/images/ticket-link/mobile-hero.png", AltText = "Nền đỏ trang quản lý tài khoản Ticket" }
                    };
                    break;
                }
                default:
                {
                    throw new ArgumentOutOfRangeException(nameof(CategoryBanerCode), CategoryBanerCode, "Loại banner không được hỗ trợ.");
                }
            }

            return View(new BannerViewModel
            {
                CategoryBanerCode = CategoryBanerCode,
                Slides = slides,
                ShowHomeFallbackDecoration = showHomeFallbackDecoration,
                HomeBannerMessage = homeBannerMessage,
                DetailTitle = detailTitle
            });
        }
    }
}

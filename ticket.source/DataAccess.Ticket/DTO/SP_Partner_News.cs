using Lib.Utils.Models;

namespace DataAccess.Ticket.DTO;

public class NewsArticleDetailDto
{
    public int ArticleID { get; set; }
    public int? CategoryID { get; set; }
    public string CategoryName { get; set; }

    public string Title { get; set; }
    public string Description { get; set; }
    public string ThumbnailUrl { get; set; }
    public string ContentHTML { get; set; }

    public DateTime? PublishedAt { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string CreatedBy { get; set; }
}
public class NewsArticleRelatedDto
{
    public int ArticleID { get; set; }
    public int? CategoryID { get; set; }
    public string CategoryName { get; set; }

    public string Title { get; set; }
    public string Description { get; set; }
    public string ThumbnailUrl { get; set; }

    public DateTime? PublishedAt { get; set; }
}
public class NewsArticleNavigationDto
{
    public string Direction { get; set; } // PREV | NEXT
    public int ArticleID { get; set; }
    public string Title { get; set; }
    public string ThumbnailUrl { get; set; }
}
public class GetNewsByIdResponse
{
    public NewsArticleDetailDto Article { get; set; }
    public List<NewsArticleRelatedDto> RelatedArticles { get; set; }= new();
    public NewsArticleNavigationDto Prev { get; set; }
    public NewsArticleNavigationDto Next { get; set; }
}
public class NewsDto
{
    public int ArticleID { get; set; }
    public int? CategoryID { get; set; }
    public string CategoryName { get; set; }

    public string Title { get; set; }
    public string Description { get; set; }
    public string ThumbnailUrl { get; set; }

    public DateTime? PublishedAt { get; set; }
}

public class NewsCategoryDto
{
    public int CategoryID { get; set; }
    public string CategoryName { get; set; }
    public int ArticleCount { get; set; }
}
public class NewsListRequest
{
    public int? CategoryID { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}
public class NewsIndexDto
{
    public NewsCategoryDto Category { get; set; }
    public List<NewsDto> Articles { get; set; } = new();
}
public class CategoryIndexDto
{
    public PagingResponse<NewsDto> Articles { get; set; } = new();
    public NewsCategoryDto Category { get; set; }
}

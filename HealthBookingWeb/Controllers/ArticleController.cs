using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class ArticleController : Controller
{
    private readonly HealthBookingDbContext _context;

    public ArticleController(HealthBookingDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(int page = 1)
    {
        int pageSize = 3;
        var articles = _context.Articles
            .OrderByDescending(a => a.CreatedAt);

        var pagedArticles = articles
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        ViewBag.TotalPages = (int)Math.Ceiling((double)articles.Count() / pageSize);
        ViewBag.CurrentPage = page;

        return View(pagedArticles);
    }


    public async Task<IActionResult> Detail(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null) return NotFound();
        return View(article);
    }

    // GET: Article/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Article/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Create(Article article)
    {
        if (article.ImageFile != null)
        {
            // Tạo đường dẫn lưu ảnh
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(article.ImageFile.FileName);
            string filePath = Path.Combine(folder, fileName);

            // Lưu ảnh
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await article.ImageFile.CopyToAsync(stream);
            }

            // Lưu đường dẫn ảnh vào DB
            article.ImagePath = "/images/" + fileName;
        }

        article.CreatedAt = DateTime.Now;
        _context.Add(article);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }


    // GET: Article/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null) return NotFound();
        return View(article);
    }
    // POST: Article/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Article article)
    {
        if (id != article.ArticleId) return NotFound();

        var existingArticle = await _context.Articles.AsNoTracking().FirstOrDefaultAsync(a => a.ArticleId == id);
        if (existingArticle == null) return NotFound();

        if (article.ImageFile != null)
        {
            // Lưu ảnh mới
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(article.ImageFile.FileName);
            string filePath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await article.ImageFile.CopyToAsync(stream);
            }

            article.ImagePath = "/images/" + fileName;
        }
        else
        {
            // Nếu không chọn ảnh mới, giữ nguyên ảnh cũ
            article.ImagePath = existingArticle.ImagePath;
        }

        article.CreatedAt = existingArticle.CreatedAt; // giữ nguyên thời gian tạo nếu cần
        try
        {
            _context.Update(article);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Articles.Any(e => e.ArticleId == id)) return NotFound();
            else throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: Article/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null) return NotFound();
        return View(article);
    }

    // POST: Article/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null) return NotFound();

        // Xoá ảnh nếu có
        if (!string.IsNullOrEmpty(article.ImagePath))
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", article.ImagePath.TrimStart('/'));
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }

        _context.Articles.Remove(article);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }


}


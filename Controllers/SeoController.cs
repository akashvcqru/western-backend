using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using western_backend.Models;

namespace western_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SeoController : ControllerBase
    {
        private readonly AppDbContext _context;
        private const string PagesSeoSettingKey = "bdm_settings_pages_seo";

        public class UpdateSeoDto
        {
            public string? MetaTitle { get; set; }
            public string? MetaDescription { get; set; }
        }

        public class UpdatePageSeoDto
        {
            public string Id { get; set; } = string.Empty;
            public string Path { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string? MetaTitle { get; set; }
            public string? MetaDescription { get; set; }
            public string? Keywords { get; set; }
        }

        private static readonly List<PageSeoItem> DefaultPages = new()
        {
            new PageSeoItem
            {
                Id = "home",
                Path = "/",
                Name = "Home",
                MetaTitle = "Western Interio | Modular Office Furniture Manufacturer Gurgaon",
                MetaDescription = "Western Interio - Think to design beyond. Modular office furniture manufacturer and interior design firm specializing in ergonomic workspace solutions."
            },
            new PageSeoItem
            {
                Id = "about",
                Path = "/about",
                Name = "About Us",
                MetaTitle = "About Us | Modular Office Furniture Manufacturer in Gurgaon",
                MetaDescription = "Learn about Western Interio, an ISO 9001:2015 certified premier modular office furniture manufacturer and turnkey interior design firm based in Gurgaon, India."
            },
            new PageSeoItem
            {
                Id = "contact",
                Path = "/contact",
                Name = "Contact Us",
                MetaTitle = "Contact Us | Office Furniture Manufacturer in Gurgaon",
                MetaDescription = "Get in touch with Western Interio Gurgaon for custom office furniture inquiries, modular workstation quotes, space planning, and turnkey interior design consultations."
            },
            new PageSeoItem
            {
                Id = "services",
                Path = "/services",
                Name = "Services",
                MetaTitle = "Turnkey Interior Design & Office Furniture Services | Western Interio",
                MetaDescription = "Discover our comprehensive workspace services including bespoke office furniture manufacturing, space planning, turnkey corporate fitouts, and ergonomic consulting."
            },
            new PageSeoItem
            {
                Id = "products",
                Path = "/products",
                Name = "All Products",
                MetaTitle = "Modular Office Furniture Products & Collections | Western Interio",
                MetaDescription = "Explore our complete range of premium modular workstations, ergonomic office chairs, conference tables, executive storage, and acoustic office furniture in Gurgaon."
            },
            new PageSeoItem
            {
                Id = "catalogues",
                Path = "/download-center",
                Name = "Catalogues / Download Center",
                MetaTitle = "Download Office Furniture Catalogues & Specs | Western Interio",
                MetaDescription = "Download official product catalogues, CAD specifications, design lookbooks, and brochure PDFs for Western Interio office furniture collections."
            },
            new PageSeoItem
            {
                Id = "gallery",
                Path = "/gallery",
                Name = "Project Gallery",
                MetaTitle = "Office Furniture Project Gallery & Workstation Portfolio | Western Interio",
                MetaDescription = "Explore our portfolio of delivered office furniture installations, executive suites, modular workstations, and collaborative spaces across Delhi NCR."
            },
            new PageSeoItem
            {
                Id = "blogs",
                Path = "/blog",
                Name = "Blog",
                MetaTitle = "Office Furniture Insights, Ergonomics & Interior Design Blogs | Western Interio",
                MetaDescription = "Stay informed with industry insights on ergonomic office seating, contemporary workstation design trends, and productive corporate workspace concepts."
            },
            new PageSeoItem
            {
                Id = "testimonials",
                Path = "/testimonials",
                Name = "Testimonials",
                MetaTitle = "Client Testimonials & Corporate Furniture Reviews | Western Interio",
                MetaDescription = "Read what leading enterprises and corporate architects say about their experience partnering with Western Interio for modular office furniture."
            },
            new PageSeoItem
            {
                Id = "clients",
                Path = "/clients",
                Name = "Our Clients",
                MetaTitle = "Our Prestigious Corporate Clients & Workspace Projects | Western Interio",
                MetaDescription = "Trusted by Fortune 500 enterprises, tech startups, and leading corporations across India for modular workstations and ergonomic office interiors."
            },
            new PageSeoItem
            {
                Id = "our-brands",
                Path = "/our-brands",
                Name = "Our Brands",
                MetaTitle = "Our Brands & Ergonomic Furniture Partners | Western Interio",
                MetaDescription = "Discover our trusted manufacturing brands, component suppliers, and premium materials engineered for commercial office durability."
            },
            new PageSeoItem
            {
                Id = "privacy",
                Path = "/privacy-policy",
                Name = "Privacy Policy",
                MetaTitle = "Privacy Policy | Western Interio",
                MetaDescription = "Review Western Interio's privacy policy outlining how customer data, inquiry submissions, and cookies are securely collected and protected."
            },
            new PageSeoItem
            {
                Id = "terms",
                Path = "/terms-of-service",
                Name = "Terms of Service",
                MetaTitle = "Terms of Service | Western Interio",
                MetaDescription = "Understand our website usage terms, furniture warranty guidelines, delivery protocols, and commercial terms of service."
            }
        };

        public SeoController(AppDbContext context)
        {
            _context = context;
        }

        private async Task<List<PageSeoItem>> GetSavedPagesSeoAsync()
        {
            var setting = await _context.Settings.FirstOrDefaultAsync(s => s.Key.ToLower() == PagesSeoSettingKey.ToLower());
            if (setting == null || string.IsNullOrWhiteSpace(setting.Value))
            {
                return new List<PageSeoItem>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<PageSeoItem>>(setting.Value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<PageSeoItem>();
            }
            catch
            {
                return new List<PageSeoItem>();
            }
        }

        // GET: api/seo/pages
        [HttpGet("pages")]
        public async Task<ActionResult<ApiResponse<List<object>>>> GetAllPagesSeo()
        {
            var savedList = await GetSavedPagesSeoAsync();
            var result = new List<object>();

            foreach (var def in DefaultPages)
            {
                var saved = savedList.FirstOrDefault(s => 
                    string.Equals(s.Id, def.Id, StringComparison.OrdinalIgnoreCase) || 
                    string.Equals(s.Path, def.Path, StringComparison.OrdinalIgnoreCase));

                bool isCustom = saved != null && (!string.IsNullOrWhiteSpace(saved.MetaTitle) || !string.IsNullOrWhiteSpace(saved.MetaDescription));

                result.Add(new
                {
                    id = def.Id,
                    path = def.Path,
                    name = def.Name,
                    metaTitle = isCustom ? saved!.MetaTitle : def.MetaTitle,
                    metaDescription = isCustom ? saved!.MetaDescription : def.MetaDescription,
                    defaultMetaTitle = def.MetaTitle,
                    defaultMetaDescription = def.MetaDescription,
                    isCustom = isCustom,
                    updatedAt = saved?.UpdatedAt
                });
            }

            return Ok(ApiResponse.Success(result, "Page SEO metadata retrieved successfully"));
        }

        // GET: api/seo/page?path=/about
        [HttpGet("page")]
        public async Task<ActionResult<ApiResponse<object>>> GetPageSeoByPath([FromQuery] string path)
        {
            if (string.IsNullOrWhiteSpace(path)) path = "/";
            path = path.Trim();
            if (!path.StartsWith("/")) path = "/" + path;

            var savedList = await GetSavedPagesSeoAsync();
            var def = DefaultPages.FirstOrDefault(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase))
                   ?? DefaultPages.FirstOrDefault(p => string.Equals(p.Path.TrimEnd('/'), path.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));

            var saved = savedList.FirstOrDefault(s => 
                string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase) || 
                (def != null && string.Equals(s.Id, def.Id, StringComparison.OrdinalIgnoreCase)));

            string metaTitle = saved?.MetaTitle ?? def?.MetaTitle ?? "Western Interio";
            string metaDescription = saved?.MetaDescription ?? def?.MetaDescription ?? "Western Interio modular office furniture.";

            return Ok(ApiResponse.Success(new
            {
                path = path,
                name = def?.Name ?? "Page",
                metaTitle = metaTitle,
                metaDescription = metaDescription,
                isCustom = !string.IsNullOrWhiteSpace(saved?.MetaTitle) || !string.IsNullOrWhiteSpace(saved?.MetaDescription)
            }));
        }

        // PUT: api/seo/pages
        [HttpPut("pages")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> SavePageSeo([FromBody] UpdatePageSeoDto dto)
        {
            if (dto == null || (string.IsNullOrWhiteSpace(dto.Id) && string.IsNullOrWhiteSpace(dto.Path)))
            {
                return BadRequest(ApiResponse.Error("Invalid page payload"));
            }

            var savedList = await GetSavedPagesSeoAsync();
            var existing = savedList.FirstOrDefault(s => 
                (!string.IsNullOrWhiteSpace(dto.Id) && string.Equals(s.Id, dto.Id, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(dto.Path) && string.Equals(s.Path, dto.Path, StringComparison.OrdinalIgnoreCase)));

            if (existing == null)
            {
                existing = new PageSeoItem
                {
                    Id = dto.Id,
                    Path = dto.Path,
                    Name = dto.Name,
                    MetaTitle = string.IsNullOrWhiteSpace(dto.MetaTitle) ? null : dto.MetaTitle.Trim(),
                    MetaDescription = string.IsNullOrWhiteSpace(dto.MetaDescription) ? null : dto.MetaDescription.Trim(),
                    Keywords = dto.Keywords,
                    UpdatedAt = DateTime.UtcNow
                };
                savedList.Add(existing);
            }
            else
            {
                existing.MetaTitle = string.IsNullOrWhiteSpace(dto.MetaTitle) ? null : dto.MetaTitle.Trim();
                existing.MetaDescription = string.IsNullOrWhiteSpace(dto.MetaDescription) ? null : dto.MetaDescription.Trim();
                existing.Keywords = dto.Keywords;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            // Clean up entries with no custom title and description
            savedList.RemoveAll(s => string.IsNullOrWhiteSpace(s.MetaTitle) && string.IsNullOrWhiteSpace(s.MetaDescription));

            var setting = await _context.Settings.FirstOrDefaultAsync(s => s.Key.ToLower() == PagesSeoSettingKey.ToLower());
            string jsonString = JsonSerializer.Serialize(savedList);

            if (setting == null)
            {
                setting = new Setting { Key = PagesSeoSettingKey, Value = jsonString };
                _context.Settings.Add(setting);
            }
            else
            {
                setting.Value = jsonString;
                _context.Settings.Update(setting);
            }

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Success<object>(null!, "Page SEO updated successfully"));
        }

        // PUT: api/seo/product/{id}
        [HttpPut("product/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateProductSeo(string id, [FromBody] UpdateSeoDto dto)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id || p.Slug == id);
            if (product == null)
            {
                return NotFound(ApiResponse.Error($"Product '{id}' not found"));
            }

            product.MetaTitle = string.IsNullOrWhiteSpace(dto.MetaTitle) ? null : dto.MetaTitle.Trim();
            product.MetaDescription = string.IsNullOrWhiteSpace(dto.MetaDescription) ? null : dto.MetaDescription.Trim();

            _context.Products.Update(product);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Success<object>(null!, "Product SEO updated successfully"));
        }

        // PUT: api/seo/category/{id}
        [HttpPut("category/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateCategorySeo(string id, [FromBody] UpdateSeoDto dto)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id || c.Slug == id);
            if (category == null)
            {
                return NotFound(ApiResponse.Error($"Category '{id}' not found"));
            }

            category.MetaTitle = string.IsNullOrWhiteSpace(dto.MetaTitle) ? null : dto.MetaTitle.Trim();
            category.MetaDescription = string.IsNullOrWhiteSpace(dto.MetaDescription) ? null : dto.MetaDescription.Trim();

            _context.Categories.Update(category);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Success<object>(null!, "Category SEO updated successfully"));
        }

        // PUT: api/seo/subcategory/{id}
        [HttpPut("subcategory/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateSubCategorySeo(string id, [FromBody] UpdateSeoDto dto)
        {
            var subCategory = await _context.SubCategories.FirstOrDefaultAsync(s => s.Id == id || s.Slug == id);
            if (subCategory == null)
            {
                return NotFound(ApiResponse.Error($"SubCategory '{id}' not found"));
            }

            subCategory.MetaTitle = string.IsNullOrWhiteSpace(dto.MetaTitle) ? null : dto.MetaTitle.Trim();
            subCategory.MetaDescription = string.IsNullOrWhiteSpace(dto.MetaDescription) ? null : dto.MetaDescription.Trim();

            _context.SubCategories.Update(subCategory);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Success<object>(null!, "SubCategory SEO updated successfully"));
        }

        // PUT: api/seo/blog/{id}
        [HttpPut("blog/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateBlogSeo(string id, [FromBody] UpdateSeoDto dto)
        {
            var blog = await _context.Blogs.FirstOrDefaultAsync(b => b.Id == id);
            if (blog == null)
            {
                return NotFound(ApiResponse.Error($"Blog '{id}' not found"));
            }

            blog.MetaTitle = string.IsNullOrWhiteSpace(dto.MetaTitle) ? null : dto.MetaTitle.Trim();
            blog.MetaDescription = string.IsNullOrWhiteSpace(dto.MetaDescription) ? null : dto.MetaDescription.Trim();

            _context.Blogs.Update(blog);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Success<object>(null!, "Blog SEO updated successfully"));
        }
    }
}

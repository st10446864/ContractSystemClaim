using System.Net.Mail;
using ContractClaimSystem.Data;
using ContractClaimSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContractClaimSystem.Controllers
{
    public class ClaimController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly long MAX_FILE_BYTES = 5 * 1024 * 1024; // 5 MB
        private readonly string[] PERMITTED_EXT = { ".pdf", ".docx", ".xlsx" };

        public ClaimController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // GET: Claim/Submit
        public IActionResult Submit() => View();

        // POST: Claim/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit([FromForm] Claim model, IFormFile? upload)
        {
            if (!ModelState.IsValid) return View(model);

            // simulate owner id if no auth yet
            model.OwnerId = 1;
            model.CreatedAt = DateTime.UtcNow;
            model.Status = ClaimStatus.Pending;

            _db.Claims.Add(model);
            await _db.SaveChangesAsync();

            if (upload != null)
            {
                var ext = Path.GetExtension(upload.FileName).ToLowerInvariant();
                if (!PERMITTED_EXT.Contains(ext) || upload.Length > MAX_FILE_BYTES)
                {
                    ModelState.AddModelError("", "Invalid file. Allowed: .pdf, .docx, .xlsx (max 5MB).");
                    // Optionally delete the claim to keep DB clean in prototype
                    return View(model);
                }

                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);
                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using var stream = System.IO.File.Create(filePath);
                await upload.CopyToAsync(stream);

                var att = new Attachment
                {
                    ClaimId = model.ClaimId,
                    FileName = upload.FileName,
                    FilePath = "/uploads/" + fileName,
                    FileSize = upload.Length
                };

                _db.Attachments.Add(att);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("MyClaims");
        }

        public async Task<IActionResult> MyClaims()
        {
            // simulate owner id
            int ownerId = 1;
            var claims = await _db.Claims
                .Include(c => c.Attachments)
                .Where(c => c.OwnerId == ownerId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(claims);
        }

        public async Task<IActionResult> Details(int id)
        {
            var claim = await _db.Claims.Include(c => c.Attachments).Include(c => c.Approvals)
                .FirstOrDefaultAsync(c => c.ClaimId == id);
            if (claim == null) return NotFound();
            return View(claim);
        }

        // Coordinator/Manager actions
        [HttpPost]
        public async Task<IActionResult> Approve(int id, string comments)
        {
            var claim = await _db.Claims.FindAsync(id);
            if (claim == null) return NotFound();
            claim.Status = ClaimStatus.Approved;
            _db.Approvals.Add(new Approval { ClaimId = id, ApproverId = 2, Decision = "Approved", Comments = comments });
            await _db.SaveChangesAsync();

            // Optionally notify via SignalR (if implemented)
            return RedirectToAction("Verify", "Approval");
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id, string comments)
        {
            var claim = await _db.Claims.FindAsync(id);
            if (claim == null) return NotFound();
            claim.Status = ClaimStatus.Rejected;
            _db.Approvals.Add(new Approval { ClaimId = id, ApproverId = 2, Decision = "Rejected", Comments = comments });
            await _db.SaveChangesAsync();
            return RedirectToAction("Verify", "Approval");
        }
    }
}

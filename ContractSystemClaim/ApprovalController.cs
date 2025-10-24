using Microsoft.AspNetCore.Mvc;
using ContractClaimSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace ContractClaimSystem.Controllers
{
    public class ApprovalController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ApprovalController(ApplicationDbContext db) { _db = db; }

        // GET: /Approval/Verify
        public async Task<IActionResult> Verify()
        {
            var pending = await _db.Claims
                .Include(c => c.Attachments)
                .Where(c => c.Status == ContractClaimSystem.Models.ClaimStatus.Pending || c.Status == ContractClaimSystem.Models.ClaimStatus.Verified)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();

            return View(pending);
        }

        // GET: /Approval/Approve (Manager view)
        public async Task<IActionResult> Approve()
        {
            var verified = await _db.Claims.Where(c => c.Status == ContractClaimSystem.Models.ClaimStatus.Verified).ToListAsync();
            return View(verified);
        }


    }   
    

}

using CMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Threading.Tasks;
using CMS.Models;
using System.Security.Claims;

namespace CMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly MongoDbContext _context;

        public AdminController(MongoDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var complaints = await _context.Complaints
                .Find(_ => true)
                .SortByDescending(c => c.CreatedDate)
                .ToListAsync();

            ViewBag.Total = complaints.Count;
            ViewBag.Pending = complaints.Count(c => c.Status == "Pending");
            ViewBag.InProgress = complaints.Count(c => c.Status == "In Progress" || c.Status == "Assigned");
            // Unassigned specific to the new "Assignments" panel
            ViewBag.Unassigned = complaints.Count(c => string.IsNullOrEmpty(c.AssignedToId));
            ViewBag.Resolved = complaints.Count(c => c.Status == "Resolved");
            ViewBag.Escalated = 3; // Mocked for now to show the UI

            // User Management Data
            ViewBag.Users = await _context.Users.Find(_ => true).ToListAsync();
            // All Officers
            ViewBag.Heads = await _context.Users.Find(u => u.Role == "DeptHead").ToListAsync();
            
            // Fetch Master Data for Departments
            var masters = await _context.Masters.Find(_ => true).FirstOrDefaultAsync();
            ViewBag.Masters = masters ?? new Master();

            return View(complaints);
        }

        [HttpPost]
        public async Task<IActionResult> EditUser(User user)
        {
            var filter = Builders<User>.Filter.Eq(u => u.Id, user.Id);
            var update = Builders<User>.Update
                .Set(u => u.FullName, user.FullName)
                .Set(u => u.MobileNo, user.MobileNo)
                .Set(u => u.Email, user.Email)
                .Set(u => u.Role, user.Role)
                .Set(u => u.Department, user.Department)
                .Set(u => u.Area, user.Area);

            await _context.Users.UpdateOneAsync(filter, update);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(User user)
        {
            await _context.Users.InsertOneAsync(user);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddDepartment(string name, string code)
        {
            var master = await _context.Masters.Find(_ => true).FirstOrDefaultAsync();
            if (master == null)
            {
                master = new Master();
                await _context.Masters.InsertOneAsync(master);
            }

            var filter = Builders<Master>.Filter.Eq(m => m.Id, master.Id);
            var update = Builders<Master>.Update.Push(m => m.Departments, new DepartmentMaster { Name = name, Code = code });
            await _context.Masters.UpdateOneAsync(filter, update);

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Reassign(string complaintId, string headId, string headName)
        {
            var filter = Builders<Complaint>.Filter.Eq(c => c.Id, complaintId);
            var update = Builders<Complaint>.Update
                .Set(c => c.AssignedToId, headId)
                .Set(c => c.AssignedToName, headName)
                .Set(c => c.Status, "Assigned");

            await _context.Complaints.UpdateOneAsync(filter, update);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(string complaintId, string status)
        {
            var filter = Builders<Complaint>.Filter.Eq(c => c.Id, complaintId);
            var update = Builders<Complaint>.Update.Set(c => c.Status, status);

            await _context.Complaints.UpdateOneAsync(filter, update);

            return RedirectToAction("Index");
        }
    }
}

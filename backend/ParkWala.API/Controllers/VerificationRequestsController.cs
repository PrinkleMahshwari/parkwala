using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.Models;

namespace ParkWala.API.Controllers
{
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    [ApiController]
    public class VerificationRequestsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VerificationRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/VerificationRequests
        [HttpGet]
        public async Task<ActionResult<IEnumerable<VerificationRequest>>> GetVerificationRequests()
        {
            return await _context.VerificationRequests.ToListAsync();
        }

        // GET: api/VerificationRequests/5
        [HttpGet("{id}")]
        public async Task<ActionResult<VerificationRequest>> GetVerificationRequest(int id)
        {
            var verificationRequest = await _context.VerificationRequests.FindAsync(id);

            if (verificationRequest == null)
            {
                return NotFound();
            }

            return verificationRequest;
        }

        // PUT: api/VerificationRequests/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutVerificationRequest(int id, VerificationRequest verificationRequest)
        {
            if (id != verificationRequest.Id)
            {
                return BadRequest();
            }

            _context.Entry(verificationRequest).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VerificationRequestExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/VerificationRequests
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<VerificationRequest>> PostVerificationRequest(VerificationRequest verificationRequest)
        {
            _context.VerificationRequests.Add(verificationRequest);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetVerificationRequest", new { id = verificationRequest.Id }, verificationRequest);
        }

        // DELETE: api/VerificationRequests/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVerificationRequest(int id)
        {
            var verificationRequest = await _context.VerificationRequests.FindAsync(id);
            if (verificationRequest == null)
            {
                return NotFound();
            }

            _context.VerificationRequests.Remove(verificationRequest);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool VerificationRequestExists(int id)
        {
            return _context.VerificationRequests.Any(e => e.Id == id);
        }
    }
}

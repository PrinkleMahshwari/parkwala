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
    public class OwnerRatingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public OwnerRatingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/OwnerRatings
        [HttpGet]
        public async Task<ActionResult<IEnumerable<OwnerRating>>> GetOwnerRatings()
        {
            return await _context.OwnerRatings.ToListAsync();
        }

        // GET: api/OwnerRatings/5
        [HttpGet("{id}")]
        public async Task<ActionResult<OwnerRating>> GetOwnerRating(int id)
        {
            var ownerRating = await _context.OwnerRatings.FindAsync(id);

            if (ownerRating == null)
            {
                return NotFound();
            }

            return ownerRating;
        }

        // PUT: api/OwnerRatings/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutOwnerRating(int id, OwnerRating ownerRating)
        {
            if (id != ownerRating.Id)
            {
                return BadRequest();
            }

            _context.Entry(ownerRating).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!OwnerRatingExists(id))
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

        // POST: api/OwnerRatings
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<OwnerRating>> PostOwnerRating(OwnerRating ownerRating)
        {
            _context.OwnerRatings.Add(ownerRating);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetOwnerRating", new { id = ownerRating.Id }, ownerRating);
        }

        // DELETE: api/OwnerRatings/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOwnerRating(int id)
        {
            var ownerRating = await _context.OwnerRatings.FindAsync(id);
            if (ownerRating == null)
            {
                return NotFound();
            }

            _context.OwnerRatings.Remove(ownerRating);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool OwnerRatingExists(int id)
        {
            return _context.OwnerRatings.Any(e => e.Id == id);
        }
    }
}

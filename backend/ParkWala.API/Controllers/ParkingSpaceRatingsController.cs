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
    public class ParkingSpaceRatingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ParkingSpaceRatingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/ParkingSpaceRatings
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ParkingSpaceRating>>> GetParkingSpaceRatings()
        {
            return await _context.ParkingSpaceRatings.ToListAsync();
        }

        // GET: api/ParkingSpaceRatings/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ParkingSpaceRating>> GetParkingSpaceRating(int id)
        {
            var parkingSpaceRating = await _context.ParkingSpaceRatings.FindAsync(id);

            if (parkingSpaceRating == null)
            {
                return NotFound();
            }

            return parkingSpaceRating;
        }

        // PUT: api/ParkingSpaceRatings/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutParkingSpaceRating(int id, ParkingSpaceRating parkingSpaceRating)
        {
            if (id != parkingSpaceRating.Id)
            {
                return BadRequest();
            }

            _context.Entry(parkingSpaceRating).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ParkingSpaceRatingExists(id))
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

        // POST: api/ParkingSpaceRatings
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<ParkingSpaceRating>> PostParkingSpaceRating(ParkingSpaceRating parkingSpaceRating)
        {
            _context.ParkingSpaceRatings.Add(parkingSpaceRating);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetParkingSpaceRating", new { id = parkingSpaceRating.Id }, parkingSpaceRating);
        }

        // DELETE: api/ParkingSpaceRatings/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteParkingSpaceRating(int id)
        {
            var parkingSpaceRating = await _context.ParkingSpaceRatings.FindAsync(id);
            if (parkingSpaceRating == null)
            {
                return NotFound();
            }

            _context.ParkingSpaceRatings.Remove(parkingSpaceRating);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool ParkingSpaceRatingExists(int id)
        {
            return _context.ParkingSpaceRatings.Any(e => e.Id == id);
        }
    }
}

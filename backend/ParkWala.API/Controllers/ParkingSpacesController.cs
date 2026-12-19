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
    public class ParkingSpacesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ParkingSpacesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/ParkingSpaces
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ParkingSpace>>> GetParkingSpaces()
        {
            return await _context.ParkingSpaces.ToListAsync();
        }

        // GET: api/ParkingSpaces/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ParkingSpace>> GetParkingSpace(int id)
        {
            var parkingSpace = await _context.ParkingSpaces.FindAsync(id);

            if (parkingSpace == null)
            {
                return NotFound();
            }

            return parkingSpace;
        }

        // PUT: api/ParkingSpaces/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutParkingSpace(int id, ParkingSpace parkingSpace)
        {
            if (id != parkingSpace.Id)
            {
                return BadRequest();
            }

            _context.Entry(parkingSpace).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ParkingSpaceExists(id))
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

        // POST: api/ParkingSpaces
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<ParkingSpace>> PostParkingSpace(ParkingSpace parkingSpace)
        {
            _context.ParkingSpaces.Add(parkingSpace);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetParkingSpace", new { id = parkingSpace.Id }, parkingSpace);
        }

        // DELETE: api/ParkingSpaces/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteParkingSpace(int id)
        {
            var parkingSpace = await _context.ParkingSpaces.FindAsync(id);
            if (parkingSpace == null)
            {
                return NotFound();
            }

            _context.ParkingSpaces.Remove(parkingSpace);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool ParkingSpaceExists(int id)
        {
            return _context.ParkingSpaces.Any(e => e.Id == id);
        }
    }
}

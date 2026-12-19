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
    public class CustomerRatingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CustomerRatingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/CustomerRatings
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CustomerRating>>> GetCustomerRatings()
        {
            return await _context.CustomerRatings.ToListAsync();
        }

        // GET: api/CustomerRatings/5
        [HttpGet("{id}")]
        public async Task<ActionResult<CustomerRating>> GetCustomerRating(int id)
        {
            var customerRating = await _context.CustomerRatings.FindAsync(id);

            if (customerRating == null)
            {
                return NotFound();
            }

            return customerRating;
        }

        // PUT: api/CustomerRatings/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCustomerRating(int id, CustomerRating customerRating)
        {
            if (id != customerRating.Id)
            {
                return BadRequest();
            }

            _context.Entry(customerRating).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CustomerRatingExists(id))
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

        // POST: api/CustomerRatings
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<CustomerRating>> PostCustomerRating(CustomerRating customerRating)
        {
            _context.CustomerRatings.Add(customerRating);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetCustomerRating", new { id = customerRating.Id }, customerRating);
        }

        // DELETE: api/CustomerRatings/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCustomerRating(int id)
        {
            var customerRating = await _context.CustomerRatings.FindAsync(id);
            if (customerRating == null)
            {
                return NotFound();
            }

            _context.CustomerRatings.Remove(customerRating);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool CustomerRatingExists(int id)
        {
            return _context.CustomerRatings.Any(e => e.Id == id);
        }
    }
}

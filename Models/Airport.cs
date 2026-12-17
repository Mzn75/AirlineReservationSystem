using System.ComponentModel.DataAnnotations;

namespace AirlineReservationSystem.Models
{
    public class Airport
    {
        public int Id { get; set; }

        [Required, StringLength(3, MinimumLength = 3)]
        public string IataCode { get; set; } = string.Empty;

        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string City { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Country { get; set; } = string.Empty;
    }
}

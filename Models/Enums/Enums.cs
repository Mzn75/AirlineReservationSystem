namespace AirlineReservationSystem.Models.Enums
{
    public class Enums
    {
        public enum SeatStatus
        {
            Available = 0,
            Locked = 1,
            Occupied = 2
        }

        public enum CabinClass
        {
            Economy = 0,
            Business = 1
        }

        public enum BookingStatus
        {
            Pending = 0,
            Confirmed = 1,
            Cancelled = 2
        }
    }
}

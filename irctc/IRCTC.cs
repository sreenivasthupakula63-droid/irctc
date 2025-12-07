using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace irctc
{
    internal class IRCTC
    {

            private readonly object _syncRoot = new object();
            private readonly Dictionary<string, Train> _trains = new Dictionary<string, Train>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<Guid, Booking> _bookings = new Dictionary<Guid, Booking>();

            // Adds a train. If the train number already exists, it will be ignored.
            public bool AddTrain(string trainNumber, string name, int totalSeats)
            {
                if (string.IsNullOrWhiteSpace(trainNumber)) throw new ArgumentException("trainNumber");
                if (totalSeats <= 0) throw new ArgumentOutOfRangeException(nameof(totalSeats));

                lock (_syncRoot)
                {
                    if (_trains.ContainsKey(trainNumber))
                        return false;

                    var t = new Train
                    {
                        TrainNumber = trainNumber,
                        Name = name ?? string.Empty,
                        TotalSeats = totalSeats,
                        AvailableSeats = totalSeats
                    };
                    _trains.Add(trainNumber, t);
                    return true;
                }
            }

            // Returns a snapshot of train info or null if not found.
            public TrainInfo GetTrainInfo(string trainNumber)
            {
                if (string.IsNullOrWhiteSpace(trainNumber)) return null;
                lock (_syncRoot)
                {
                    Train t;
                    if (!_trains.TryGetValue(trainNumber, out t)) return null;
                    return new TrainInfo
                    {
                        TrainNumber = t.TrainNumber,
                        Name = t.Name,
                        TotalSeats = t.TotalSeats,
                        AvailableSeats = t.AvailableSeats
                    };
                }
            }

            // Lists all trains, optionally filtered by predicate.
            public IReadOnlyList<TrainInfo> ListTrains(Func<TrainInfo, bool> filter = null)
            {
                lock (_syncRoot)
                {
                    var snapshot = _trains.Values
                        .Select(t => new TrainInfo
                        {
                            TrainNumber = t.TrainNumber,
                            Name = t.Name,
                            TotalSeats = t.TotalSeats,
                            AvailableSeats = t.AvailableSeats
                        })
                        .ToList();

                    if (filter != null)
                        snapshot = snapshot.Where(filter).ToList();

                    return snapshot;
                }
            }

            // Attempts to book 'seats' on the given train. Returns true and sets bookingId on success.
            public bool TryBook(string trainNumber, int seats, out Guid bookingId)
            {
                bookingId = Guid.Empty;
                if (string.IsNullOrWhiteSpace(trainNumber)) return false;
                if (seats <= 0) return false;

                lock (_syncRoot)
                {
                    Train t;
                    if (!_trains.TryGetValue(trainNumber, out t)) return false;
                    if (t.AvailableSeats < seats) return false;

                    t.AvailableSeats -= seats;
                    var booking = new Booking
                    {
                        BookingId = Guid.NewGuid(),
                        TrainNumber = trainNumber,
                        SeatsBooked = seats,
                        Timestamp = DateTime.UtcNow
                    };
                    _bookings.Add(booking.BookingId, booking);
                    bookingId = booking.BookingId;
                    return true;
                }
            }

            // Cancels a booking and restores seats. Returns true if booking existed and was cancelled.
            public bool CancelBooking(Guid bookingId)
            {
                if (bookingId == Guid.Empty) return false;

                lock (_syncRoot)
                {
                    Booking b;
                    if (!_bookings.TryGetValue(bookingId, out b)) return false;
                    Train t;
                    if (_trains.TryGetValue(b.TrainNumber, out t))
                    {
                        // Restore seats but do not exceed TotalSeats.
                        t.AvailableSeats = Math.Min(t.TotalSeats, t.AvailableSeats + b.SeatsBooked);
                    }
                    _bookings.Remove(bookingId);
                    return true;
                }
            }

            // Returns booking details or null if not found.
            public BookingInfo GetBooking(Guid bookingId)
            {
                if (bookingId == Guid.Empty) return null;
                lock (_syncRoot)
                {
                    Booking b;
                    if (!_bookings.TryGetValue(bookingId, out b)) return null;
                    return new BookingInfo
                    {
                        BookingId = b.BookingId,
                        TrainNumber = b.TrainNumber,
                        SeatsBooked = b.SeatsBooked,
                        Timestamp = b.Timestamp
                    };
                }
            }

            // Private domain models - encapsulated within IRCTC class.
            private class Train
            {
                public string TrainNumber { get; set; }
                public string Name { get; set; }
                public int TotalSeats { get; set; }
                public int AvailableSeats { get; set; }
            }

            private class Booking
            {
                public Guid BookingId { get; set; }
                public string TrainNumber { get; set; }
                public int SeatsBooked { get; set; }
                public DateTime Timestamp { get; set; }
            }

            // DTOs exposed to callers.
            public class TrainInfo
            {
                public string TrainNumber { get; set; }
                public string Name { get; set; }
                public int TotalSeats { get; set; }
                public int AvailableSeats { get; set; }
            }

            public class BookingInfo
            {
                public Guid BookingId { get; set; }
                public string TrainNumber { get; set; }
                public int SeatsBooked { get; set; }
                public DateTime Timestamp { get; set; }
            }
        }
    }











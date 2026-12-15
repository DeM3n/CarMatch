using System;
using System.Collections.Generic;

namespace CarMatch.Core
{
    public class TrayController
    {
        public const int MatchCount = 3;

        private readonly List<TraySlotItem> _items = new List<TraySlotItem>();

        public int Capacity { get; }
        public int Count => _items.Count;
        public IReadOnlyList<TraySlotItem> Items => _items;

        public int PendingArrivalCount
        {
            get
            {
                int pending = 0;
                for (int i = 0; i < _items.Count; i++)
                {
                    if (!_items[i].HasArrived)
                    {
                        pending++;
                    }
                }
                return pending;
            }
        }

        public bool IsFullAndStuck => _items.Count >= Capacity && PendingArrivalCount == 0 && !HasArrivedMatch();

        public TrayController(int capacity = 7)
        {
            if (capacity < MatchCount)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Tray capacity must be at least 3.");
            }

            Capacity = capacity;
        }

        public bool CanReserve()
        {
            return _items.Count < Capacity;
        }

        public TrayInsertResult ReserveCar(int carId, CarColor color)
        {
            if (!CanReserve())
            {
                throw new InvalidOperationException("Cannot reserve tray slot: tray is full.");
            }

            int lastSameColorIndex = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Color == color)
                {
                    lastSameColorIndex = i;
                }
            }

            int insertIndex = lastSameColorIndex >= 0 ? lastSameColorIndex + 1 : _items.Count;

            var shiftedIds = new List<int>();
            for (int i = insertIndex; i < _items.Count; i++)
            {
                shiftedIds.Add(_items[i].CarId);
            }

            _items.Insert(insertIndex, new TraySlotItem(carId, color));
            return new TrayInsertResult(insertIndex, _items.Count, shiftedIds);
        }

        public bool MarkArrived(int carId)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].CarId == carId)
                {
                    _items[i].HasArrived = true;
                    return true;
                }
            }

            return false;
        }

        public bool HasArrivedMatch()
        {
            return TryFindFirstArrivedMatchColor(out _);
        }

        public List<TrayMatchResult> ResolveArrivedMatches()
        {
            var results = new List<TrayMatchResult>();

            while (TryFindFirstArrivedMatchColor(out CarColor matchedColor))
            {
                var clearedIds = new List<int>(MatchCount);
                for (int i = 0; i < _items.Count && clearedIds.Count < MatchCount; i++)
                {
                    if (_items[i].Color == matchedColor && _items[i].HasArrived)
                    {
                        clearedIds.Add(_items[i].CarId);
                        _items.RemoveAt(i);
                        i--;
                    }
                }

                results.Add(new TrayMatchResult(matchedColor, clearedIds));
            }

            return results;
        }

        public int IndexOfCar(int carId)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].CarId == carId)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool TryFindFirstArrivedMatchColor(out CarColor matchedColor)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (!_items[i].HasArrived)
                {
                    continue;
                }

                CarColor color = _items[i].Color;
                int count = 0;
                for (int j = i; j < _items.Count; j++)
                {
                    if (_items[j].Color == color && _items[j].HasArrived)
                    {
                        count++;
                        if (count == MatchCount)
                        {
                            matchedColor = color;
                            return true;
                        }
                    }
                }
            }

            matchedColor = default;
            return false;
        }
    }
}

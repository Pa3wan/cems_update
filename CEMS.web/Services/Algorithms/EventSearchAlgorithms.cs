using CEMS.Web.Models.Domain;

namespace CEMS.Web.Services.Algorithms;

/// <summary>
/// Hand-written algorithms — PRD Section 8.2.
/// IMPORTANT: Do NOT replace these with LINQ OrderBy/Where one-liners.
/// The point is to demonstrate algorithm design for the rubric.
/// Time complexities are noted per PRD requirement.
/// </summary>
public static class EventSearchAlgorithms
{
    /// <summary>
    /// Insertion Sort by EventDate ascending — O(n²) worst case, O(n) best case (already sorted).
    /// Sorts the list in-place.
    /// PRD Section 8.2 — must use actual insertion sort, not OrderBy().
    /// </summary>
    public static void InsertionSortByDate(List<Event> events)
    {
        for (int i = 1; i < events.Count; i++)
        {
            Event key = events[i];
            int j = i - 1;

            // Shift elements that are greater than key one position ahead
            while (j >= 0 && events[j].EventDate > key.EventDate)
            {
                events[j + 1] = events[j];
                j--;
            }

            events[j + 1] = key;
        }
    }

    /// <summary>
    /// Binary Search by EventDate — O(log n).
    /// PRECONDITION: list must already be sorted by EventDate (call InsertionSortByDate first).
    /// Returns ALL events on the target date (walks left and right from the found index).
    /// PRD Section 8.2 — must use actual binary search, not .Where().
    /// </summary>
    public static List<Event> BinarySearchByDate(List<Event> sortedEvents, DateTime targetDate)
    {
        int left = 0;
        int right = sortedEvents.Count - 1;
        int found = -1;

        DateOnly target = DateOnly.FromDateTime(targetDate);

        while (left <= right)
        {
            int mid = left + (right - left) / 2;
            DateOnly midDate = DateOnly.FromDateTime(sortedEvents[mid].EventDate);

            if (midDate == target)
            {
                found = mid;
                break;
            }
            else if (midDate < target)
            {
                left = mid + 1;
            }
            else
            {
                right = mid - 1;
            }
        }

        if (found == -1)
            return new List<Event>();

        // Walk left and right from found index to collect ALL events on that date
        var results = new List<Event>();

        int walk = found;
        while (walk >= 0 && DateOnly.FromDateTime(sortedEvents[walk].EventDate) == target)
        {
            results.Add(sortedEvents[walk]);
            walk--;
        }

        walk = found + 1;
        while (walk < sortedEvents.Count && DateOnly.FromDateTime(sortedEvents[walk].EventDate) == target)
        {
            results.Add(sortedEvents[walk]);
            walk++;
        }

        return results;
    }

    /// <summary>
    /// Linear Keyword Search — O(n).
    /// Searches Name and Description for a case-insensitive keyword match.
    /// PRD Section 8.2.
    /// </summary>

    public static List<Event> LinearKeywordSearch(List<Event> events, string keyword)
    {
        var results = new List<Event>();

        foreach (Event ev in events)
        {
            bool match = false;

            // Check Name and Description
            if (ev.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                ev.Description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                match = true;
            }

            // Check Venue names
            if (!match)
            {
                foreach (var evVen in ev.EventVenues)
                {
                    if (evVen.Venue?.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        match = true;
                        break;
                    }
                }
            }

            // Check Activity names and types
            if (!match)
            {
                foreach (var evAct in ev.EventActivities)
                {
                    if (evAct.Activity?.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        evAct.Activity?.Type.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        match = true;
                        break;
                    }
                }
            }

            if (match)
                results.Add(ev);
        }
        return results;
    }
}
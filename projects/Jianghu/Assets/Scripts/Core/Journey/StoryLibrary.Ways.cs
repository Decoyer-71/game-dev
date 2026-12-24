using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>길 찾기 — 어느 길목으로 나가야 그곳에 닿는가. 표지판이 읽는다.</summary>
    public sealed partial class StoryLibrary
    {
        /// <summary>여기서 나서면 처음 지나는 길목과 걸리는 날수. 이미 그곳이거나 닿지 못하면 null. state 를 주면 아직 닫힌 석실은 지나지 않는다.</summary>
        public (FieldGate Gate, int Days)? WayTo(string from, string to, JourneyState state = null)
        {
            if (from == to || !places.ContainsKey(from) || !places.ContainsKey(to)) return null;
            var days = new Dictionary<string, int> { [from] = 0 };
            var steps = new Dictionary<string, int> { [from] = 0 };
            var first = new Dictionary<string, FieldGate>();
            var open = new List<string> { from };
            while (open.Count > 0)
            {
                // 날수가 적은 곳부터, 같으면 덜 옮겨 다니는 곳부터
                string near = open[0];
                foreach (string each in open) if (days[each] < days[near] || days[each] == days[near] && steps[each] < steps[near]) near = each;
                open.Remove(near);
                if (near == to) return (first[to], days[to]);
                Place place = places[near];
                if (place.Field == null) continue;
                foreach (FieldGate gate in place.Field.Gates)
                {
                    if (!places.ContainsKey(gate.To) || state != null && IsSealed(state, gate.To)) continue;
                    int spent = days[near] + System.Math.Max(0, DaysTo(near, gate.To)), walked = steps[near] + 1;
                    if (days.TryGetValue(gate.To, out int known) && (known < spent || known == spent && steps[gate.To] <= walked)) continue;
                    days[gate.To] = spent;
                    steps[gate.To] = walked;
                    first[gate.To] = near == from ? gate : first[near];
                    if (!open.Contains(gate.To)) open.Add(gate.To);
                }
            }
            return null;
        }

        /// <summary>그 길목으로 나가야 가까운 고을들. 가까운 것부터. 길목 바로 앞의 곳은 뺀다.</summary>
        public List<(string Name, int Days)> Beyond(string here, FieldGate gate)
        {
            var found = new List<(string Name, int Days)>();
            foreach (Place place in places.Values)
            {
                if (place.IsDistrict || place.IsRoad || place.Name == gate.To) continue;
                (FieldGate Gate, int Days)? way = WayTo(here, place.Name);
                if (way != null && way.Value.Gate == gate) found.Add((place.Name, way.Value.Days));
            }
            found.Sort((a, b) => a.Days != b.Days ? a.Days.CompareTo(b.Days) : string.CompareOrdinal(a.Name, b.Name));
            return found;
        }
    }
}

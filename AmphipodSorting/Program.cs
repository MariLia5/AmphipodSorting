using System;
using System.Collections.Generic;
using System.Linq;

namespace AmphipodSorting
{
    class Program
    {
        private const int A = 0;
        private const int B = 1;
        private const int C = 2;
        private const int D = 3;

        private static readonly int[] Costs = { 1, 10, 100, 1000 };
        private static readonly int[] RoomEntrances = { 2, 4, 6, 8 };
        private static readonly HashSet<int> ForbiddenPositions = new HashSet<int> { 2, 4, 6, 8 };

        static void Main(string[] args)
        {
            string[] lines = ReadInput();

            if (lines.Length < 5)
            {
                Console.WriteLine("Invalid input format");
                return;
            }

            int roomDepth = lines.Length - 3;
            State initialState = ParseState(lines, roomDepth);
            long result = FindMinimumEnergy(initialState, roomDepth);
            Console.WriteLine(result);
        }

        private static string[] ReadInput()
        {
            List<string> lines = new List<string>();
            string line;

            while ((line = Console.ReadLine()) != null)
            {
                string trimmedLine = line.Trim();
                if (trimmedLine.Length > 0)
                {
                    lines.Add(line);
                }
            }

            return lines.ToArray();
        }

        private static State ParseState(string[] lines, int roomDepth)
        {
            char[][] rooms = new char[4][];
            for (int i = 0; i < 4; i++)
            {
                rooms[i] = new char[roomDepth];
                for (int j = 0; j < roomDepth; j++)
                {
                    rooms[i][j] = '.';
                }
            }

            for (int depth = 0; depth < roomDepth; depth++)
            {
                string roomLine = lines[2 + depth];
                if (roomLine.Length > 3) rooms[0][depth] = roomLine[3];
                if (roomLine.Length > 5) rooms[1][depth] = roomLine[5];
                if (roomLine.Length > 7) rooms[2][depth] = roomLine[7];
                if (roomLine.Length > 9) rooms[3][depth] = roomLine[9];
            }

            char[] hallway = new char[11];
            for (int i = 0; i < hallway.Length; i++)
            {
                hallway[i] = '.';
            }

            return new State(hallway, rooms);
        }

        private static long FindMinimumEnergy(State initialState, int roomDepth)
        {
            var priorityQueue = new SortedDictionary<long, Queue<State>>();
            var distances = new Dictionary<State, long>();

            distances[initialState] = 0;
            Enqueue(priorityQueue, 0, initialState);

            while (priorityQueue.Count > 0)
            {
                var first = priorityQueue.First();
                long currentCost = first.Key;
                State current = Dequeue(priorityQueue, currentCost);

                if (IsTargetState(current, roomDepth))
                {
                    return currentCost;
                }

                long currentDistance;
                if (distances.TryGetValue(current, out currentDistance) && currentCost > currentDistance)
                    continue;

                foreach (var move in GetPossibleMoves(current, roomDepth))
                {
                    State nextState = move.Item1;
                    int cost = move.Item2;
                    long newCost = currentCost + cost;

                    long existingDistance;
                    if (!distances.TryGetValue(nextState, out existingDistance) || newCost < existingDistance)
                    {
                        distances[nextState] = newCost;
                        Enqueue(priorityQueue, newCost, nextState);
                    }
                }
            }

            return -1;
        }

        private static void Enqueue(SortedDictionary<long, Queue<State>> queue, long priority, State state)
        {
            if (!queue.ContainsKey(priority))
            {
                queue[priority] = new Queue<State>();
            }
            queue[priority].Enqueue(state);
        }

        private static State Dequeue(SortedDictionary<long, Queue<State>> queue, long priority)
        {
            var stateQueue = queue[priority];
            State state = stateQueue.Dequeue();
            if (stateQueue.Count == 0)
            {
                queue.Remove(priority);
            }
            return state;
        }

        private static bool IsTargetState(State state, int roomDepth)
        {
            for (int room = 0; room < 4; room++)
            {
                char targetChar = GetCharForRoom(room);
                for (int depth = 0; depth < roomDepth; depth++)
                {
                    if (state.Rooms[room][depth] != targetChar)
                        return false;
                }
            }
            return true;
        }

        private static char GetCharForRoom(int room)
        {
            switch (room)
            {
                case A: return 'A';
                case B: return 'B';
                case C: return 'C';
                case D: return 'D';
                default: throw new ArgumentException("Invalid room");
            }
        }

        private static int GetRoomForChar(char c)
        {
            switch (c)
            {
                case 'A': return A;
                case 'B': return B;
                case 'C': return C;
                case 'D': return D;
                default: throw new ArgumentException("Invalid character");
            }
        }

        private static IEnumerable<Tuple<State, int>> GetPossibleMoves(State state, int roomDepth)
        {
            // Movement from hallway to rooms
            for (int hallwayPos = 0; hallwayPos < state.Hallway.Length; hallwayPos++)
            {
                if (state.Hallway[hallwayPos] != '.')
                {
                    char amphipod = state.Hallway[hallwayPos];
                    int targetRoom = GetRoomForChar(amphipod);

                    if (CanEnterRoom(state, targetRoom, roomDepth))
                    {
                        int entrance = RoomEntrances[targetRoom];

                        if (IsPathClear(state.Hallway, hallwayPos, entrance))
                        {
                            int steps = Math.Abs(hallwayPos - entrance);
                            int targetDepth = GetTargetDepth(state, targetRoom, roomDepth);
                            if (targetDepth >= 0)
                            {
                                steps += targetDepth + 1;
                                int cost = steps * Costs[GetRoomForChar(amphipod)];

                                char[] newHallway = (char[])state.Hallway.Clone();
                                newHallway[hallwayPos] = '.';

                                char[][] newRooms = CloneRooms(state.Rooms);
                                newRooms[targetRoom][targetDepth] = amphipod;

                                yield return Tuple.Create(new State(newHallway, newRooms), cost);
                            }
                        }
                    }
                }
            }

            // Movement from rooms to hallway
            for (int room = 0; room < 4; room++)
            {
                for (int depth = 0; depth < roomDepth; depth++)
                {
                    if (state.Rooms[room][depth] != '.' && ShouldMoveFromRoom(state, room, depth, roomDepth))
                    {
                        char amphipod = state.Rooms[room][depth];

                        for (int hallwayPos = 0; hallwayPos < state.Hallway.Length; hallwayPos++)
                        {
                            if (state.Hallway[hallwayPos] == '.' && !ForbiddenPositions.Contains(hallwayPos))
                            {
                                int entrance = RoomEntrances[room];

                                if (IsPathClear(state.Hallway, entrance, hallwayPos))
                                {
                                    int steps = depth + 1 + Math.Abs(hallwayPos - entrance);
                                    int cost = steps * Costs[GetRoomForChar(amphipod)];

                                    char[] newHallway = (char[])state.Hallway.Clone();
                                    newHallway[hallwayPos] = amphipod;

                                    char[][] newRooms = CloneRooms(state.Rooms);
                                    newRooms[room][depth] = '.';

                                    yield return Tuple.Create(new State(newHallway, newRooms), cost);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static bool CanEnterRoom(State state, int room, int roomDepth)
        {
            for (int depth = 0; depth < roomDepth; depth++)
            {
                char c = state.Rooms[room][depth];
                if (c != '.' && GetRoomForChar(c) != room)
                    return false;
            }
            return true;
        }

        private static int GetTargetDepth(State state, int room, int roomDepth)
        {
            for (int depth = roomDepth - 1; depth >= 0; depth--)
            {
                if (state.Rooms[room][depth] == '.')
                    return depth;
            }
            return -1;
        }

        private static bool ShouldMoveFromRoom(State state, int room, int depth, int roomDepth)
        {
            char amphipod = state.Rooms[room][depth];
            int targetRoom = GetRoomForChar(amphipod);

            if (room == targetRoom)
            {
                for (int d = depth; d < roomDepth; d++)
                {
                    if (GetRoomForChar(state.Rooms[room][d]) != room)
                        return true;
                }
                return false;
            }

            for (int d = 0; d < depth; d++)
            {
                if (state.Rooms[room][d] != '.')
                    return false;
            }

            return true;
        }

        private static bool IsPathClear(char[] hallway, int from, int to)
        {
            int step = from < to ? 1 : -1;
            for (int pos = from + step; pos != to + step; pos += step)
            {
                if (pos < 0 || pos >= hallway.Length) continue;
                if (hallway[pos] != '.')
                    return false;
            }
            return true;
        }

        private static char[][] CloneRooms(char[][] rooms)
        {
            char[][] newRooms = new char[rooms.Length][];
            for (int i = 0; i < rooms.Length; i++)
            {
                newRooms[i] = (char[])rooms[i].Clone();
            }
            return newRooms;
        }
    }

    public class State : IEquatable<State>
    {
        public char[] Hallway { get; }
        public char[][] Rooms { get; }

        public State(char[] hallway, char[][] rooms)
        {
            Hallway = hallway;
            Rooms = rooms;
        }

        public bool Equals(State other)
        {
            if (other == null) return false;

            for (int i = 0; i < Hallway.Length; i++)
            {
                if (Hallway[i] != other.Hallway[i]) return false;
            }

            for (int i = 0; i < Rooms.Length; i++)
            {
                for (int j = 0; j < Rooms[i].Length; j++)
                {
                    if (Rooms[i][j] != other.Rooms[i][j]) return false;
                }
            }
            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as State);
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (char c in Hallway)
            {
                hash = hash * 31 + c;
            }
            foreach (var room in Rooms)
            {
                foreach (char c in room)
                {
                    hash = hash * 31 + c;
                }
            }
            return hash;
        }
    }
}
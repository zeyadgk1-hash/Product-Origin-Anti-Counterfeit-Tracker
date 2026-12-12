using System;
using System.Collections.Generic;

namespace SupplyChainProject
{
    public enum NodeType
    {
        RawMaterial,
        Factory,
        Product,
        Warehouse,
        Store
    }

    public class SupplyNode
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public NodeType Type { get; set; }
        public List<SupplyNode> PreviousNodes { get; set; }
        public List<SupplyNode> Children { get; set; }

        public SupplyNode(string id, string name, NodeType type)
        {
            Id = id;
            Name = name;
            Type = type;
            PreviousNodes = new List<SupplyNode>();
            Children = new List<SupplyNode>();
        }

        public override string ToString()
        {
            return $"{Id} - {Name} ({Type})";
        }
    }

    public class SupplyChainDag
    {
        private readonly Dictionary<string, SupplyNode> nodes;

        public SupplyChainDag()
        {
            nodes = new Dictionary<string, SupplyNode>(StringComparer.OrdinalIgnoreCase);
        }

        public bool AddNode(string id, string name, NodeType type)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
                return false;

            if (nodes.ContainsKey(id))
                return false;

            nodes.Add(id, new SupplyNode(id, name, type));
            return true;
        }

        private bool HasPath(string startId, string targetId)
        {
            Stack<SupplyNode> stack = new Stack<SupplyNode>();
            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            stack.Push(nodes[startId]);

            while (stack.Count > 0)
            {
                SupplyNode current = stack.Pop();
                if (current.Id.Equals(targetId, StringComparison.OrdinalIgnoreCase))
                    return true;

                if (!visited.Add(current.Id))
                    continue;

                foreach (SupplyNode next in current.Children)
                {
                    stack.Push(next);
                }
            }

            return false;
        }

        public bool AddEdge(string fromId, string toId)
        {
            if (string.IsNullOrWhiteSpace(fromId) || string.IsNullOrWhiteSpace(toId))
                return false;

            if (!nodes.ContainsKey(fromId) || !nodes.ContainsKey(toId))
                return false;

            if (fromId.Equals(toId, StringComparison.OrdinalIgnoreCase))
                return false;

            SupplyNode fromNode = nodes[fromId];
            SupplyNode toNode = nodes[toId];

            if (fromNode.Children.Contains(toNode))
                return false;

            if (HasPath(toId, fromId))
                return false;

            fromNode.Children.Add(toNode);
            toNode.PreviousNodes.Add(fromNode);
            return true;
        }

        public List<SupplyNode> TraceOrigin(string nodeId)
        {
            List<SupplyNode> result = new List<SupplyNode>();
            if (string.IsNullOrWhiteSpace(nodeId) || !nodes.ContainsKey(nodeId))
                return result;

            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CollectOrigins(nodes[nodeId], visited, result);
            return result;
        }

        private void CollectOrigins(SupplyNode current, HashSet<string> visited, List<SupplyNode> result)
        {
            if (!visited.Add(current.Id))
                return;

            foreach (SupplyNode previous in current.PreviousNodes)
            {
                CollectOrigins(previous, visited, result);
            }

            result.Add(current);
        }

        public List<SupplyNode> GetDescendants(string nodeId)
        {
            List<SupplyNode> result = new List<SupplyNode>();
            if (string.IsNullOrWhiteSpace(nodeId) || !nodes.ContainsKey(nodeId))
                return result;

            Queue<SupplyNode> queue = new Queue<SupplyNode>();
            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SupplyNode startNode = nodes[nodeId];
            visited.Add(startNode.Id);

            foreach (SupplyNode next in startNode.Children)
            {
                queue.Enqueue(next);
            }

            while (queue.Count > 0)
            {
                SupplyNode current = queue.Dequeue();
                result.Add(current);

                foreach (SupplyNode next in current.Children)
                {
                    if (visited.Add(next.Id))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return result;
        }

        public SupplyNode? GetNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return null;

            nodes.TryGetValue(nodeId, out SupplyNode? node);
            return node;
        }

        public IEnumerable<SupplyNode> GetAllNodes()
        {
            return nodes.Values;
        }
    }
}

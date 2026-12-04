
using System;
using System.Collections.Generic;

namespace SupplyChainProject
{
    // Types of nodes in the supply chain
    public enum NodeType
    {
        RawMaterial,
        Product,
        Warehouse,
        Store
    }

    // Represents one node in the supply chain
    public class SupplyNode
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public NodeType Type { get; set; }

        // Nodes connected before this node
        public List<SupplyNode> PreviousNodes { get; set; }

        // Nodes connected after this node
        public List<SupplyNode> NextNodes { get; set; }

        public SupplyNode(string id, string name, NodeType type)
        {
            ID = id;
            Name = name;
            Type = type;

            PreviousNodes = new List<SupplyNode>();
            NextNodes = new List<SupplyNode>();
        }

        public override string ToString()
        {
            return ID + " - " + Name + " (" + Type + ")";
        }
    }

    // Manages the Supply Chain DAG
    public class SupplyChainDag
    {
        private Dictionary<string, SupplyNode> nodes;

        public SupplyChainDag()
        {
            nodes = new Dictionary<string, SupplyNode>(
                StringComparer.OrdinalIgnoreCase
            );
        }

        // 1. Add a new node
        public bool AddNode(string id, string name, NodeType type)
        {
            if (string.IsNullOrWhiteSpace(id) ||
                string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            if (nodes.ContainsKey(id))
            {
                return false;
            }

            SupplyNode newNode = new SupplyNode(id, name, type);

            nodes.Add(id, newNode);

            return true;
        }

        // 2. Check if a path exists between two nodes
        private bool HasPath(string startId, string targetId)
        {
            Stack<SupplyNode> stack = new Stack<SupplyNode>();
            HashSet<string> visited =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            stack.Push(nodes[startId]);

            while (stack.Count > 0)
            {
                SupplyNode current = stack.Pop();

                if (current.ID.Equals(
                    targetId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (visited.Contains(current.ID))
                    continue;

                visited.Add(current.ID);

                foreach (SupplyNode next in current.NextNodes)
                {
                    stack.Push(next);
                }
            }

            return false;
        }

        // 3. Add an edge without creating a cycle
        public bool AddEdge(string fromId, string toId)
        {
            if (string.IsNullOrWhiteSpace(fromId) ||
                string.IsNullOrWhiteSpace(toId))
            {
                return false;
            }

            if (!nodes.ContainsKey(fromId) ||
                !nodes.ContainsKey(toId))
            {
                return false;
            }

            if (fromId.Equals(
                toId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            SupplyNode fromNode = nodes[fromId];
            SupplyNode toNode = nodes[toId];

            // Prevent duplicate edges
            if (fromNode.NextNodes.Contains(toNode))
            {
                return false;
            }

            // If a path already exists from toNode to fromNode,
            // adding this edge would create a cycle.
            if (HasPath(toId, fromId))
            {
                return false;
            }

            fromNode.NextNodes.Add(toNode);
            toNode.PreviousNodes.Add(fromNode);

            return true;
        }

        // 4. Trace all ancestors from the original source
        public List<SupplyNode> TraceOrigin(string nodeId)
        {
            List<SupplyNode> result = new List<SupplyNode>();

            if (string.IsNullOrWhiteSpace(nodeId) ||
                !nodes.ContainsKey(nodeId))
            {
                return result;
            }

            HashSet<string> visited =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            CollectOrigins(nodes[nodeId], visited, result);

            return result;
        }

        // Helper method for tracing origins
        private void CollectOrigins(
            SupplyNode current,
            HashSet<string> visited,
            List<SupplyNode> result)
        {
            if (visited.Contains(current.ID))
                return;

            visited.Add(current.ID);

            foreach (SupplyNode previous in current.PreviousNodes)
            {
                CollectOrigins(previous, visited, result);
            }

            result.Add(current);
        }

        // 5. Get all descendants using BFS
        public List<SupplyNode> GetDescendants(string nodeId)
        {
            List<SupplyNode> result = new List<SupplyNode>();

            if (string.IsNullOrWhiteSpace(nodeId) ||
                !nodes.ContainsKey(nodeId))
            {
                return result;
            }

            Queue<SupplyNode> queue = new Queue<SupplyNode>();

            HashSet<string> visited =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            SupplyNode startNode = nodes[nodeId];

            visited.Add(startNode.ID);

            foreach (SupplyNode next in startNode.NextNodes)
            {
                queue.Enqueue(next);
            }

            while (queue.Count > 0)
            {
                SupplyNode current = queue.Dequeue();

                if (visited.Contains(current.ID))
                    continue;

                visited.Add(current.ID);

                result.Add(current);

                foreach (SupplyNode next in current.NextNodes)
                {
                    if (!visited.Contains(next.ID))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return result;
        }

        // 6. Get a node by its ID
        public SupplyNode FindNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return null;

            SupplyNode node;

            if (nodes.TryGetValue(nodeId, out node))
                return node;

            return null;
        }

        // 7. Get all nodes
        public IEnumerable<SupplyNode> GetAllNodes()
        {
            return nodes.Values;
        }
    }
}
SupplyChainDag dag = new SupplyChainDag();

// Add nodes
dag.AddNode("R1", "Raw Materials", NodeType.RawMaterial);
dag.AddNode("F1", "Factory", NodeType.Product);
dag.AddNode("W1", "Main Warehouse", NodeType.Warehouse);
dag.AddNode("S1", "City Store", NodeType.Store);
dag.AddNode("P1", "Final Product", NodeType.Product);

// Connect nodes
dag.AddEdge("R1", "F1");
dag.AddEdge("F1", "P1");
dag.AddEdge("P1", "W1");
dag.AddEdge("W1", "S1");

// Test TraceOrigin
List<SupplyNode> origin = dag.TraceOrigin("S1");

foreach (SupplyNode node in origin)
{
    Console.WriteLine(node);
}

// Test GetDescendants
List<SupplyNode> descendants = dag.GetDescendants("R1");

foreach (SupplyNode node in descendants)
{
    Console.WriteLine(node);
}

// Test cycle prevention
bool result = dag.AddEdge("S1", "R1");

Console.WriteLine("Cycle allowed: " + result);﻿

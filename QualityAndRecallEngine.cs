using System;
using System.Collections.Generic;

namespace SupplyChainProject
{
    public enum InspectionResult { Safe, Defective }

    public class Batch
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool HasDefect { get; set; }

        public Batch(string id, string name, bool hasDefect = false)
        {
            Id = id;
            Name = name;
            HasDefect = hasDefect;
        }

        public override string ToString()
        {
            return $"{Id} - {Name} {(HasDefect ? "[Defective]" : "[Pending]")}";
        }
    }

    public class InspectionReport
    {
        public Batch Batch { get; set; } = null!;
        public InspectionResult Result { get; set; }

        public override string ToString() =>
            $"Batch {Batch.Id} ({Batch.Name}): {(Result == InspectionResult.Safe ? "سليمة" : "فيها عيب")}";
    }

    public class RecallItem
    {
        public string NodeId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public NodeType Type { get; set; }
        public int Level { get; set; }

        public override string ToString() => $"[L{Level}] {Type}: {Name} ({NodeId})";
    }

    public class MyQueue<T>
    {
        private sealed class Node
        {
            public T Value = default!;
            public Node? Next;
        }

        private Node? head;
        private Node? tail;
        public int Count { get; private set; }

        public void Enqueue(T value)
        {
            Node n = new Node { Value = value };
            if (tail == null)
                head = tail = n;
            else
            {
                tail.Next = n;
                tail = n;
            }
            Count++;
        }

        public T Dequeue()
        {
            if (head == null)
                throw new InvalidOperationException("Queue is empty");

            T v = head.Value;
            head = head.Next;
            if (head == null)
                tail = null;
            Count--;
            return v;
        }

        public bool IsEmpty => Count == 0;

        public List<T> ToList()
        {
            List<T> list = new List<T>();
            for (Node? n = head; n != null; n = n.Next)
            {
                list.Add(n.Value);
            }
            return list;
        }
    }

    public class QualityAndRecallEngine
    {
        private readonly MyQueue<Batch> inspectionQueue = new MyQueue<Batch>();
        private readonly SupplyChainDag dag;

        public QualityAndRecallEngine(SupplyChainDag dag)
        {
            this.dag = dag ?? throw new ArgumentNullException(nameof(dag));
        }

        public void EnqueueBatch(Batch batch)
        {
            if (batch == null)
                throw new ArgumentNullException(nameof(batch));

            inspectionQueue.Enqueue(batch);
        }

        public InspectionReport? InspectNextBatch()
        {
            if (inspectionQueue.IsEmpty)
                return null;

            Batch batch = inspectionQueue.Dequeue();
            return new InspectionReport
            {
                Batch = batch,
                Result = batch.HasDefect ? InspectionResult.Defective : InspectionResult.Safe
            };
        }

        public int PendingCount => inspectionQueue.Count;

        public List<Batch> GetPendingBatches() => inspectionQueue.ToList();

        public List<RecallItem> RecallBadBatch(string badBatchId)
        {
            List<RecallItem> result = new List<RecallItem>();
            SupplyNode? start = dag.GetNode(badBatchId);
            if (start == null)
                return result;

            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { start.Id };
            Queue<(SupplyNode node, int level)> queue = new Queue<(SupplyNode, int)>();
            queue.Enqueue((start, 0));

            while (queue.Count > 0)
            {
                var (current, level) = queue.Dequeue();
                if (level > 0)
                {
                    result.Add(new RecallItem
                    {
                        NodeId = current.Id,
                        Name = current.Name,
                        Type = current.Type,
                        Level = level
                    });
                }

                foreach (SupplyNode next in current.Children)
                {
                    if (visited.Add(next.Id))
                    {
                        queue.Enqueue((next, level + 1));
                    }
                }
            }

            return result;
        }
    }
}

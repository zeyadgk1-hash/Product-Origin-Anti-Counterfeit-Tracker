//بيكتب كusing System;
using System.Collections.Generic;

namespace SupplyChain
{
    public enum InspectionResult { Safe, Defective }

    public class Batch
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool HasDefect { get; set; }

        public Batch(string id, string name, bool hasDefect = false)
        {
            Id = id; Name = name; HasDefect = hasDefect;
        }
    }

    public class InspectionReport
    {
        public Batch Batch { get; set; }
        public InspectionResult Result { get; set; }
        public override string ToString() =>
            $"Batch {Batch.Id} ({Batch.Name}): {(Result == InspectionResult.Safe ? "سليمة" : "فيها عيب")}";
    }

    public class RecallItem
    {
        public string NodeId { get; set; }
        public string Name { get; set; }
        public NodeType Type { get; set; }
        public int Level { get; set; }
        public override string ToString() => $"[L{Level}] {Type}: {Name} ({NodeId})";
    }

    public class MyQueue<T>
    {
        private class Node { public T Value; public Node Next; }
        private Node head, tail;
        public int Count { get; private set; }

        public void Enqueue(T value)
        {
            var n = new Node { Value = value };
            if (tail == null) head = tail = n;
            else { tail.Next = n; tail = n; }
            Count++;
        }

        public T Dequeue()
        {
            if (head == null) throw new InvalidOperationException("Queue is empty");
            T v = head.Value;
            head = head.Next;
            if (head == null) tail = null;
            Count--;
            return v;
        }

        public bool IsEmpty => Count == 0;

        public List<T> ToList()
        {
            var list = new List<T>();
            for (var n = head; n != null; n = n.Next) list.Add(n.Value);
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
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            inspectionQueue.Enqueue(batch);
        }

        public InspectionReport InspectNextBatch()
        {
            if (inspectionQueue.IsEmpty) return null;

            Batch batch = inspectionQueue.Dequeue();
            return new InspectionReport
            {
                Batch = batch,
                Result = Inspect(batch)
            };
        }

        public int PendingCount => inspectionQueue.Count;

        public List<Batch> GetPendingBatches() => inspectionQueue.ToList();

        private InspectionResult Inspect(Batch batch) =>
            batch.HasDefect ? InspectionResult.Defective : InspectionResult.Safe;

        public List<RecallItem> RecallBadBatch(string badBatchId)
        {
            var result = new List<RecallItem>();

            SupplyNode start = dag.GetNode(badBatchId);
            if (start == null) return result;

            var visited = new HashSet<string> { start.Id };
            var queue = new Queue<(SupplyNode node, int level)>();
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
                        queue.Enqueue((next, level + 1));
                }
            }

            return result;
        }
    }
}ود الـ Queue لمعالجة الشحنات بالترتيب (EnqueueBatch, InspectNextBatch)
//وكود خوارزمية BFS لاستخراج كل المنتجات والمحلات المتأثرة بشحنة فاسدة (RecallBadBatch).

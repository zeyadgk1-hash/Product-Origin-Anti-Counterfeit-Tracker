using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SupplyChainProject
{
    public class SerialLookupReport
    {
        public VerificationStatus Status { get; set; }
        public string ProductId { get; set; }
        public int VerificationCount { get; set; }
        public List<SupplyNode> Lineage { get; set; } = new List<SupplyNode>();
        public string SummaryText { get; set; }
    }

    public class RecallSummaryReport
    {
        public string SourceBatchId { get; set; }
        public List<RecallItem> AffectedNodes { get; set; } = new List<RecallItem>();
        public int AffectedProductsCount { get; set; }
        public int AffectedWarehousesCount { get; set; }
        public int AffectedStoresCount { get; set; }
        public string FormattedReport { get; set; }
    }

    public class DashboardController
    {
        public SupplyChainDag Dag { get; }
        public SerialVerifier Verifier { get; }
        public QualityAndRecallEngine Engine { get; }

        public DashboardController()
        {
            Dag = new SupplyChainDag();
            Verifier = new SerialVerifier();
            Engine = new QualityAndRecallEngine(Dag);
            SeedSampleData();
        }

        public void SeedSampleData()
        {
            // Raw materials
            Dag.AddNode("RM-01", "شحنة ألومنيوم خام رقم 1", NodeType.RawMaterial);
            Dag.AddNode("RM-02", "شحنة بلاستيك طبي رقم 2", NodeType.RawMaterial);

            // Factories
            Dag.AddNode("FC-01", "مصنع الدلتا للتجميع", NodeType.Factory);

            // Products
            Dag.AddNode("PRD-101", "خلاط كهربائي موديل X1", NodeType.Product);
            Dag.AddNode("PRD-102", "غلاية ذكية موديل Z4", NodeType.Product);

            // Warehouses
            Dag.AddNode("WH-01", "مخزن القاهرة الرئيسي", NodeType.Warehouse);
            Dag.AddNode("WH-02", "مخزن الإسكندرية الإقليمي", NodeType.Warehouse);

            // Stores
            Dag.AddNode("ST-01", "متجر المعادي", NodeType.Store);
            Dag.AddNode("ST-02", "متجر مدينة نصر", NodeType.Store);
            Dag.AddNode("ST-03", "متجر سموحة", NodeType.Store);

            // Edges (DAG)
            Dag.AddEdge("RM-01", "FC-01");
            Dag.AddEdge("RM-02", "FC-01");
            Dag.AddEdge("FC-01", "PRD-101");
            Dag.AddEdge("FC-01", "PRD-102");
            Dag.AddEdge("PRD-101", "WH-01");
            Dag.AddEdge("PRD-102", "WH-01");
            Dag.AddEdge("PRD-102", "WH-02");
            Dag.AddEdge("WH-01", "ST-01");
            Dag.AddEdge("WH-01", "ST-02");
            Dag.AddEdge("WH-02", "ST-03");

            // Registered original serial numbers
            Verifier.RegisterSerial("SN-X1-001", "PRD-101");
            Verifier.RegisterSerial("SN-X1-002", "PRD-101");
            Verifier.RegisterSerial("SN-Z4-001", "PRD-102");

            // Batches waiting in inspection queue
            Engine.EnqueueBatch(new Batch("RM-01", "شحنة ألومنيوم خام رقم 1", hasDefect: true));
            Engine.EnqueueBatch(new Batch("RM-02", "شحنة بلاستيك طبي رقم 2", hasDefect: false));
            Engine.EnqueueBatch(new Batch("B-103", "شحنة تغليف كرتوني", hasDefect: false));
        }

        public SerialLookupReport CheckSerialAndLineage(string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(serialNumber))
            {
                return new SerialLookupReport
                {
                    Status = VerificationStatus.Counterfeit,
                    SummaryText = "من فضلك أدخل رقم تسلسلي صحيح أولاً."
                };
            }

            VerificationStatus status = Verifier.VerifySerial(
                serialNumber,
                out string productId,
                out int checkCount);

            List<SupplyNode> lineage = string.IsNullOrWhiteSpace(productId)
                ? new List<SupplyNode>()
                : Dag.TraceOrigin(productId);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"السيريال: {serialNumber.Trim().ToUpperInvariant()}");
            sb.AppendLine($"الحالة: {TranslateStatus(status)} (عدد مرات الفحص: {checkCount})");

            if (!string.IsNullOrWhiteSpace(productId))
            {
                sb.AppendLine($"المنتج المرتبط: {productId}");
            }

            if (lineage.Count > 0)
            {
                sb.AppendLine("شجرة النسب (من المصدر للمنتج):");
                for (int i = 0; i < lineage.Count; i++)
                {
                    string prefix = i == 0 ? "  [الأصل] " : new string(' ', i * 2) + "└─ ";
                    sb.AppendLine($"{prefix}{lineage[i]}");
                }
            }

            return new SerialLookupReport
            {
                Status = status,
                ProductId = productId,
                VerificationCount = checkCount,
                Lineage = lineage,
                SummaryText = sb.ToString()
            };
        }

        public string AddBatchToQueue(string batchId, string batchName, bool hasDefect)
        {
            if (string.IsNullOrWhiteSpace(batchId) || string.IsNullOrWhiteSpace(batchName))
                return "يرجى إدخال كود الشحنة واسمها.";

            Engine.EnqueueBatch(new Batch(batchId.Trim().ToUpperInvariant(), batchName.Trim(), hasDefect));
            return $"تمت إضافة الشحنة {batchId.Trim().ToUpperInvariant()} إلى طابور الفحص.";
        }

        public string InspectNextInQueue()
        {
            InspectionReport report = Engine.InspectNextBatch();
            if (report == null)
                return "طابور الفحص فارغ حالياً.";

            return report.ToString();
        }

        public List<Batch> GetQueueSnapshot()
        {
            return Engine.GetPendingBatches();
        }

        public List<SupplyNode> GetRawMaterialBatches()
        {
            return Dag.GetAllNodes()
                      .Where(n => n.Type == NodeType.RawMaterial)
                      .ToList();
        }

        public RecallSummaryReport TriggerProductRecall(string badBatchId)
        {
            if (string.IsNullOrWhiteSpace(badBatchId))
            {
                return new RecallSummaryReport
                {
                    FormattedReport = "اختر أو أدخل كود الشحنة الفاسدة أولاً."
                };
            }

            List<RecallItem> affected = Engine.RecallBadBatch(badBatchId.Trim());
            int products = affected.Count(x => x.Type == NodeType.Product);
            int warehouses = affected.Count(x => x.Type == NodeType.Warehouse);
            int stores = affected.Count(x => x.Type == NodeType.Store);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"تقرير الاستدعاء الطارئ للشحنة: {badBatchId.Trim().ToUpperInvariant()}");
            sb.AppendLine($"إجمالي العناصر المتأثرة: {affected.Count} | منتجات: {products} | مخازن: {warehouses} | متاجر: {stores}");
            sb.AppendLine(new string('-', 45));

            if (affected.Count == 0)
            {
                sb.AppendLine("لا توجد فروع أو متاجر متأثرة مسجلة لهذه الشحنة.");
            }
            else
            {
                foreach (RecallItem item in affected)
                {
                    sb.AppendLine(item.ToString());
                }
            }

            return new RecallSummaryReport
            {
                SourceBatchId = badBatchId.Trim().ToUpperInvariant(),
                AffectedNodes = affected,
                AffectedProductsCount = products,
                AffectedWarehousesCount = warehouses,
                AffectedStoresCount = stores,
                FormattedReport = sb.ToString()
            };
        }

        private string TranslateStatus(VerificationStatus status)
        {
            return status switch
            {
                VerificationStatus.Valid => "أصلي / سليم (Valid)",
                VerificationStatus.Duplicate => "مكرر / مشبوه (Duplicate)",
                _ => "مزور أو غير مسجل (Counterfeit)"
            };
        }
    }
}
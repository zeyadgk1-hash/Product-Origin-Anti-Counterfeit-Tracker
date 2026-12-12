using System;

namespace SupplyChainProject
{
    public enum VerificationStatus
    {
        Valid,
        Duplicate,
        Counterfeit
    }

    public class SerialData
    {
        public string SerialNumber { get; set; }
        public string ProductId { get; set; }
        public int VerificationCount { get; set; }

        public SerialData(string serialNumber, string productId)
        {
            SerialNumber = serialNumber;
            ProductId = productId;
            VerificationCount = 0;
        }
    }

    public class SerialVerifier
    {
        private sealed class HashNode
        {
            public SerialData Value { get; set; }
            public HashNode? Next { get; set; }

            public HashNode(SerialData value)
            {
                Value = value;
            }
        }

        private const int TABLE_SIZE = 101;
        private readonly HashNode?[] table;

        public SerialVerifier()
        {
            table = new HashNode?[TABLE_SIZE];
        }

        private int HashFunction(string serial)
        {
            unchecked
            {
                int hash = 0;
                foreach (char c in serial.ToUpperInvariant())
                {
                    hash = (hash * 31 + c) % TABLE_SIZE;
                }
                return Math.Abs(hash % TABLE_SIZE);
            }
        }

        public bool RegisterSerial(string serial, string productId)
        {
            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(productId))
                return false;

            string normalized = serial.Trim().ToUpperInvariant();
            int index = HashFunction(normalized);
            HashNode? current = table[index];

            while (current != null)
            {
                if (current.Value.SerialNumber == normalized)
                    return false;

                current = current.Next;
            }

            HashNode newNode = new HashNode(new SerialData(normalized, productId.Trim()))
            {
                Next = table[index]
            };
            table[index] = newNode;
            return true;
        }

        public VerificationStatus VerifySerial(string serial, out string? linkedProductId, out int checkCount)
        {
            linkedProductId = null;
            checkCount = 0;

            if (string.IsNullOrWhiteSpace(serial))
                return VerificationStatus.Counterfeit;

            string normalized = serial.Trim().ToUpperInvariant();
            int index = HashFunction(normalized);
            HashNode? current = table[index];

            while (current != null)
            {
                if (current.Value.SerialNumber == normalized)
                {
                    linkedProductId = current.Value.ProductId;
                    if (current.Value.VerificationCount > 0)
                    {
                        current.Value.VerificationCount++;
                        checkCount = current.Value.VerificationCount;
                        return VerificationStatus.Duplicate;
                    }

                    current.Value.VerificationCount++;
                    checkCount = current.Value.VerificationCount;
                    return VerificationStatus.Valid;
                }

                current = current.Next;
            }

            return VerificationStatus.Counterfeit;
        }
    }
}

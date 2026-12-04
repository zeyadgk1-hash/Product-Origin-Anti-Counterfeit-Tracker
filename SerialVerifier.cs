using System;

namespace ProductVerification
{
    // Possible verification results
    public enum VerificationStatus
    {
        Valid,
        Duplicate,
        Counterfeit
    }

    // Stores serial number information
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
        private const int TABLE_SIZE = 100;

        // Hash Table implemented using an array of Linked Lists
        private LinkedListNode<SerialData>[] table;

        // Constructor
        public SerialVerifier()
        {
            table = new LinkedListNode<SerialData>[TABLE_SIZE];
        }

        // Hash Function: converts serial number into an array index
        private int HashFunction(string serial)
        {
            int hash = 0;

            foreach (char c in serial)
            {
                hash = (hash * 31 + c) % TABLE_SIZE;
            }

            return hash;
        }

        // Register a new original serial number
        public bool RegisterSerial(string serial, string productId)
        {
            if (string.IsNullOrWhiteSpace(serial) ||
                string.IsNullOrWhiteSpace(productId))
            {
                return false;
            }

            int index = HashFunction(serial);

            // Check if serial already exists
            LinkedListNode<SerialData> current = table[index];

            while (current != null)
            {
                if (current.Value.SerialNumber == serial)
                {
                    Console.WriteLine("Serial already registered!");
                    return false;
                }

                current = current.Next;
            }

            // Insert new serial at the beginning of the linked list
            SerialData newData = new SerialData(serial, productId);

            LinkedListNode<SerialData> newNode =
                new LinkedListNode<SerialData>(newData);

            if (table[index] != null)
            {
                newNode.Next = table[index];
                table[index].Previous = newNode;
            }

            table[index] = newNode;

            return true;
        }

        // Verify a serial number
        public VerificationStatus VerifySerial(string serial)
        {
            if (string.IsNullOrWhiteSpace(serial))
            {
                return VerificationStatus.Counterfeit;
            }

            int index = HashFunction(serial);

            LinkedListNode<SerialData> current = table[index];

            while (current != null)
            {
                if (current.Value.SerialNumber == serial)
                {
                    // If previously verified, it is suspicious
                    if (current.Value.VerificationCount > 0)
                    {
                        current.Value.VerificationCount++;
                        return VerificationStatus.Duplicate;
                    }

                    // First successful verification
                    current.Value.VerificationCount++;

                    return VerificationStatus.Valid;
                }

                current = current.Next;
            }

            // Serial does not exist
            return VerificationStatus.Counterfeit;
        }

        // Display all registered serial numbers
        public void DisplayAllSerials()
        {
            Console.WriteLine("\nRegistered Serial Numbers:");

            for (int i = 0; i < TABLE_SIZE; i++)
            {
                LinkedListNode<SerialData> current = table[i];

                while (current != null)
                {
                    Console.WriteLine(
                        "Serial: " + current.Value.SerialNumber +
                        " | Product ID: " + current.Value.ProductId +
                        " | Verification Count: " +
                        current.Value.VerificationCount
                    );

                    current = current.Next;
                }
            }
        }
    }

    // Testing the SerialVerifier class
    class Program
    {
        static void Main(string[] args)
        {
            SerialVerifier verifier = new SerialVerifier();

            // Register original products
            Console.WriteLine("Registering Products:");

            Console.WriteLine(
                verifier.RegisterSerial("ABC123", "P001")
            );

            Console.WriteLine(
                verifier.RegisterSerial("XYZ456", "P002")
            );

            Console.WriteLine(
                verifier.RegisterSerial("DEF789", "P003")
            );

            // Try registering the same serial again
            Console.WriteLine("\nRegistering Duplicate:");

            Console.WriteLine(
                verifier.RegisterSerial("ABC123", "P004")
            );

            // Verify serial numbers
            Console.WriteLine("\nVerification Results:");

            Console.WriteLine(
                "ABC123: " + verifier.VerifySerial("ABC123")
            );

            Console.WriteLine(
                "ABC123: " + verifier.VerifySerial("ABC123")
            );

            Console.WriteLine(
                "XYZ456: " + verifier.VerifySerial("XYZ456")
            );

            Console.WriteLine(
                "TEST999: " + verifier.VerifySerial("TEST999")
            );

            // Display stored data
            verifier.DisplayAllSerials();
        }
    }
}
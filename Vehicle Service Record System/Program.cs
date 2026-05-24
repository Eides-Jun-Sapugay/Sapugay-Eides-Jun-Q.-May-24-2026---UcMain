using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace VehicleServiceRecords
{
    class Program
    {
        static string dataFolder = "Data";
        static string recordsFile = "Data/records.txt";
        static string auditFile = "Data/audit_log.txt";
        static string reportFile = "Data/report.txt";

        static void Main(string[] args)
        {
            InitializeStorage();

            while (true)
            {
                Console.Clear();

                Console.WriteLine("===== VEHICLE SERVICE RECORD SYSTEM =====");
                Console.WriteLine("1. Add Record");
                Console.WriteLine("2. View Records");
                Console.WriteLine("3. Search Record");
                Console.WriteLine("4. Update Record");
                Console.WriteLine("5. Delete Record");
                Console.WriteLine("6. Generate Report");
                Console.WriteLine("7. Exit");

                Console.Write("Select Option: ");
                string choice = Console.ReadLine();

                if (choice == "1") AddRecord();
                else if (choice == "2") ViewRecords();
                else if (choice == "3") SearchRecord();
                else if (choice == "4") UpdateRecord();
                else if (choice == "5") DeleteRecord();
                else if (choice == "6") GenerateReport();
                else if (choice == "7") return;
                else
                {
                    Console.WriteLine("Invalid choice.");
                    Pause();
                }
            }
        }

       
        static void InitializeStorage()
        {
            if (!Directory.Exists(dataFolder))
                Directory.CreateDirectory(dataFolder);

            if (!File.Exists(recordsFile)) File.Create(recordsFile).Close();
            if (!File.Exists(auditFile)) File.Create(auditFile).Close();
            if (!File.Exists(reportFile)) File.Create(reportFile).Close();

            LogAction("SYSTEM", "Initialized");
        }

        
        static void AddRecord()
        {
            Console.Clear();

            string id = GenerateRecordId();

            Console.Write("Owner Name: ");
            string owner = Console.ReadLine();

            Console.Write("Plate Number: ");
            string plate = Console.ReadLine();

            if (IsDuplicatePlate(plate))
            {
                Console.WriteLine("Duplicate plate.");
                Pause();
                return;
            }

            Console.Write("Vehicle Type: ");
            string vehicle = Console.ReadLine();

            Console.Write("Service Type: ");
            string service = Console.ReadLine();

            Console.Write("Mechanic Name: ");
            string mechanic = Console.ReadLine();

            Console.Write("Service Cost: ");
            double cost;

            if (!double.TryParse(Console.ReadLine(), out cost))
            {
                Console.WriteLine("Invalid cost.");
                Pause();
                return;
            }

            string created = DateTime.Now.ToString();
            string updated = created;
            string active = "True";

            string checksum = GenerateChecksum(owner, plate, vehicle, service, mechanic, cost.ToString());

            string record = id + "|" + owner + "|" + plate + "|" + vehicle + "|" + service + "|" +
                            mechanic + "|" + cost + "|" + created + "|" + updated + "|" + active + "|" + checksum;

            File.AppendAllText(recordsFile, record + Environment.NewLine);

            LogAction("ADD", id);

            Console.WriteLine("Record Added.");
            Pause();
        }

        
        static void ViewRecords()
        {
            Console.Clear();

            string[] lines = File.ReadAllLines(recordsFile);

            Console.WriteLine("===== ACTIVE RECORDS =====");

            foreach (string line in lines)
            {
                if (line.Trim() == "") continue;

                string[] d = line.Split('|');

                if (d[9] == "True")
                {
                    Console.WriteLine("--------------------------------");
                    Console.WriteLine("ID: " + d[0]);
                    Console.WriteLine("Owner: " + d[1]);
                    Console.WriteLine("Plate: " + d[2]);
                    Console.WriteLine("Vehicle: " + d[3]);
                    Console.WriteLine("Service: " + d[4]);
                    Console.WriteLine("Mechanic: " + d[5]);
                    Console.WriteLine("Cost: " + d[6]);
                }
            }

            LogAction("READ", "View");
            Pause();
        }

        
        static void SearchRecord()
        {
            Console.Clear();
            Console.Write("Search keyword: ");
            string key = Console.ReadLine().ToLower();

            string[] lines = File.ReadAllLines(recordsFile);
            bool found = false;

            foreach (string line in lines)
            {
                if (line.Trim() == "") continue;

                string[] d = line.Split('|');

                if (d[9] == "True")
                {
                    if (d[1].ToLower().Contains(key) || d[2].ToLower().Contains(key))
                    {
                        found = true;
                        Console.WriteLine("ID: " + d[0] + " | Owner: " + d[1] + " | Plate: " + d[2]);
                    }
                }
            }

            if (!found)
                Console.WriteLine("No record found.");

            LogAction("SEARCH", key);
            Pause();
        }

        
        static void UpdateRecord()
        {
            Console.Clear();
            Console.Write("Enter ID: ");
            string id = Console.ReadLine();

            string[] lines = File.ReadAllLines(recordsFile);
            List<string> updated = new List<string>();

            bool found = false;

            foreach (string line in lines)
            {
                if (line.Trim() == "") continue;

                string[] d = line.Split('|');

                if (d[0] == id && d[9] == "True")
                {
                    found = true;

                    Console.Write("New Service: ");
                    string service = Console.ReadLine();
                    if (service != "") d[4] = service;

                    Console.Write("New Mechanic: ");
                    string mech = Console.ReadLine();
                    if (mech != "") d[5] = mech;

                    Console.Write("New Cost: ");
                    string costInput = Console.ReadLine();

                    double cost;
                    if (double.TryParse(costInput, out cost))
                        d[6] = cost.ToString();

                    d[8] = DateTime.Now.ToString();

                    d[10] = GenerateChecksum(d[1], d[2], d[3], d[4], d[5], d[6]);

                    updated.Add(string.Join("|", d));

                    LogAction("UPDATE", id);
                }
                else
                {
                    updated.Add(line);
                }
            }

            File.WriteAllLines(recordsFile, updated.ToArray());

            Console.WriteLine(found ? "Updated." : "Not found.");
            Pause();
        }

       
        static void DeleteRecord()
        {
            Console.Clear();
            Console.Write("Enter ID: ");
            string id = Console.ReadLine();

            string[] lines = File.ReadAllLines(recordsFile);
            List<string> updated = new List<string>();

            bool found = false;

            foreach (string line in lines)
            {
                string[] d = line.Split('|');

                if (d[0] == id)
                {
                    found = true;
                    d[9] = "False";
                    updated.Add(string.Join("|", d));
                    LogAction("DELETE", id);
                }
                else
                {
                    updated.Add(line);
                }
            }

            File.WriteAllLines(recordsFile, updated.ToArray());

            Console.WriteLine(found ? "Deleted." : "Not found.");
            Pause();
        }

        
        static void GenerateReport()
        {
            string[] lines = File.ReadAllLines(recordsFile);

            Dictionary<string, int> report = new Dictionary<string, int>();

            foreach (string line in lines)
            {
                if (line.Trim() == "") continue;

                string[] d = line.Split('|');

                if (d[9] == "True")
                {
                    if (!report.ContainsKey(d[4]))
                        report[d[4]] = 0;

                    report[d[4]]++;
                }
            }

            List<string> output = new List<string>();

            Console.WriteLine("===== REPORT =====");

            foreach (KeyValuePair<string, int> r in report)
            {
                string line = r.Key + " = " + r.Value;
                Console.WriteLine(line);
                output.Add(line);
            }

            File.WriteAllLines(reportFile, output.ToArray());

            LogAction("REPORT", "Generated");
            Pause();
        }

        
        static string GenerateRecordId()
        {
            return "VSR-" + DateTime.Now.Ticks;
        }

        static bool IsDuplicatePlate(string plate)
        {
            string[] lines = File.ReadAllLines(recordsFile);

            foreach (string line in lines)
            {
                string[] d = line.Split('|');

                if (d.Length > 2)
                {
                    if (d[2].ToLower() == plate.ToLower() && d[9] == "True")
                        return true;
                }
            }

            return false;
        }

        static string GenerateChecksum(params string[] input)
        {
            SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("", input)));

            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < bytes.Length; i++)
                sb.Append(bytes[i].ToString("x2"));

            return sb.ToString();
        }

        static void LogAction(string action, string details)
        {
            File.AppendAllText(auditFile,
                DateTime.Now.ToString() + " | " + action + " | " + details + Environment.NewLine);
        }

        static void Pause()
        {
            Console.WriteLine("\nPress any key...");
            Console.ReadKey();
        }
    }
}
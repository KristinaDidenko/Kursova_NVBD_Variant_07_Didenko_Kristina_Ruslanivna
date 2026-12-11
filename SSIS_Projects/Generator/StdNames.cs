// Приводить імена завдань і компонентів потоку даних до стандартних назв SSIS,
// як їх дає Visual Studio при перетягуванні з Toolbox (Execute SQL Task, Data Flow Task, OLE DB Source ...).
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.SqlServer.Dts.Runtime;
using Microsoft.SqlServer.Dts.Pipeline.Wrapper;

namespace HrEtlGenerator
{
    public static class StdNames
    {
        static readonly Dictionary<string, string> TaskNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "STOCK:SQLTask", "Execute SQL Task" },
            { "STOCK:PipelineTask", "Data Flow Task" },
            { "STOCK:SEQUENCE", "Sequence Container" },
            { "STOCK:FOREACHLOOP", "Foreach Loop Container" },
            { "STOCK:FORLOOP", "For Loop Container" },
            { "STOCK:ScriptTask", "Script Task" },
            { "STOCK:ExecutePackageTask", "Execute Package Task" },
            { "STOCK:FileSystemTask", "File System Task" },
            { "Microsoft.ExecuteSQLTask", "Execute SQL Task" },
            { "Microsoft.Pipeline", "Data Flow Task" },
            { "Microsoft.ScriptTask", "Script Task" },
            { "Microsoft.ExecutePackageTask", "Execute Package Task" }
        };

        static readonly Dictionary<string, string> CompNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Microsoft.OLEDBSource", "OLE DB Source" },
            { "Microsoft.OLEDBDestination", "OLE DB Destination" },
            { "Microsoft.FlatFileSource", "Flat File Source" },
            { "Microsoft.DerivedColumn", "Derived Column" },
            { "Microsoft.DataConvert", "Data Conversion" },
            { "Microsoft.ConditionalSplit", "Conditional Split" },
            { "Microsoft.Lookup", "Lookup" },
            { "Microsoft.RowCount", "Row Count" },
            { "Microsoft.UnionAll", "Union All" },
            { "Microsoft.Aggregate", "Aggregate" },
            { "{FC58D298-4FC7-413C-9E80-D312C7D9D2B1}", "Flat File Source" },
            { "{378AD921-5B32-4299-B927-057D91107F7F}", "Data Conversion" },
            { "{DBDDDFC9-220D-440F-9788-C942987B2BF9}", "Row Count" },
            { "{6FB871A7-7C0F-4421-A691-CF8734E3EBE5}", "OLE DB Destination" },
            { "{6BFE6AAA-2B4E-4633-B621-0BB8810A3FCF}", "OLE DB Source" },
            { "{11603DAE-8E2F-4545-A083-45E3B1EF640E}", "Lookup" },
            { "{20FC3112-A1B6-4158-86A7-C03142A565BD}", "Conditional Split" },
            { "{366C7B66-EC78-4F92-95FE-44FFDA11E184}", "Derived Column" },
            { "{A92E5B94-9978-45B9-98F4-FAC7AF2282AF}", "Union All" },
            { "{04A12DBA-D0AB-45DC-A022-99CC70EC93C2}", "Aggregate" }
        };

        public static void Apply(Package p)
        {
            var cnt = new Dictionary<string, int>();
            Walk(p, cnt);
            foreach (DtsEventHandler eh in p.EventHandlers) Walk(eh, cnt);
        }

        static string Next(Dictionary<string, int> cnt, string baseName)
        {
            int n;
            cnt.TryGetValue(baseName, out n);
            cnt[baseName] = n + 1;
            return n == 0 ? baseName : baseName + " " + n;
        }

        static void Walk(IDTSSequence seq, Dictionary<string, int> cnt)
        {
            foreach (Executable e in seq.Executables)
            {
                var c = (DtsContainer)e;
                string key = c is Sequence ? "STOCK:SEQUENCE" : c is ForEachLoop ? "STOCK:FOREACHLOOP" : c is ForLoop ? "STOCK:FORLOOP" : c.CreationName;
                string baseName;
                if (!TaskNames.TryGetValue(key ?? "", out baseName))
                {
                    baseName = null;
                    var h = c as TaskHost;
                    if (h != null)
                    {
                        string tn = h.InnerObject == null ? "" : h.InnerObject.GetType().Name;
                        if (h.InnerObject is MainPipe) baseName = "Data Flow Task";
                        else if (tn.Contains("ExecuteSQL")) baseName = "Execute SQL Task";
                        else if (tn.Contains("ScriptTask")) baseName = "Script Task";
                        else if (tn.Contains("ExecutePackage") || (c.CreationName ?? "").Contains("ExecutePackage")) baseName = "Execute Package Task";
                        else Console.WriteLine("  [StdNames] невідоме завдання: " + c.Name + " / " + tn + " / " + c.CreationName);
                    }
                }
                if (baseName != null)
                {
                    string nm = Next(cnt, baseName);
                    c.Name = nm;
                    c.Description = baseName;
                }
                var th = c as TaskHost;
                if (th != null && th.InnerObject is MainPipe) Components((MainPipe)th.InnerObject);
                var sub = c as IDTSSequence;
                if (sub != null) Walk(sub, cnt);
            }
        }

        static void Components(MainPipe pipe)
        {
            var cnt = new Dictionary<string, int>();
            foreach (IDTSComponentMetaData100 c in pipe.ComponentMetaDataCollection)
            {
                string baseName;
                if (!CompNames.TryGetValue(c.ComponentClassID.Split(',')[0], out baseName))
                {
                    Console.WriteLine("  [StdNames] невідомий компонент: " + c.Name + " / " + c.ComponentClassID);
                    continue;
                }
                c.Name = Next(cnt, baseName);
                c.Description = baseName;
                if (baseName == "Conditional Split")
                {
                    int k = 1;
                    foreach (IDTSOutput100 o in c.OutputCollection)
                    {
                        if (o.IsErrorOut) continue;
                        bool isCase = false;
                        foreach (IDTSCustomProperty100 pr in o.CustomPropertyCollection)
                            if (pr.Name == "FriendlyExpression") isCase = true;
                        if (isCase) o.Name = "Case " + (k++);
                        else o.Name = "Conditional Split Default Output";
                        o.Description = "";
                    }
                }
            }
        }
    }
}

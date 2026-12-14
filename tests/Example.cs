using System;
using System.IO;
class Example {
    static void Main() {
        var name=Environment.GetEnvironmentVariable("NEXUSDESK_TEST_MARKER");
        if(!String.IsNullOrEmpty(name) && Path.GetFileName(name)=="started.txt")
            File.WriteAllText(name,Directory.GetCurrentDirectory());
    }
}

using System;
using System.Text.Json.Nodes;

byte[] body = System.Text.Encoding.UTF8.GetBytes("{\"data\":{\"items\":[{\"id\":\"1\",\"name\":\"N\"}],\"next_cursor\":\"same\"}");
try
{
    var node = JsonNode.Parse(body);
    Console.WriteLine("PARSE OK: " + node!.ToJsonString());
}
catch (Exception ex)
{
    Console.WriteLine("PARSE THREW: " + ex.GetType().Name + " :: " + ex.Message);
}

byte[] bad = System.Text.Encoding.UTF8.GetBytes("{not-json");
try
{
    var node = JsonNode.Parse(bad);
    Console.WriteLine("BAD PARSE OK");
}
catch (Exception ex)
{
    Console.WriteLine("BAD PARSE THREW: " + ex.GetType().Name + " :: " + ex.Message);
}

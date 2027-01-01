// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#:project AnointedAutomation.Concepts/AnointedAutomation.Concepts.csproj
#pragma warning disable IL2026
#pragma warning disable IL3050
using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AnointedAutomation.Concepts;

JsonSerializerOptions options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
Console.WriteLine("AGAPE");
Console.WriteLine(JsonSerializer.Serialize(new Agape(), options));
Console.WriteLine("COMPASSION");
Console.WriteLine(JsonSerializer.Serialize(VirtueCatalog.Concept(VirtueId.Compassion), options));

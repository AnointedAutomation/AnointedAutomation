1: // Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
2: using System;
3: using System.Collections.Generic;
4: using System.IO;
5: using System.Linq;
6: using Microsoft.CodeAnalysis;
7: using Microsoft.CodeAnalysis.CSharp;
8: using Microsoft.CodeAnalysis.CSharp.Syntax;
9: using Microsoft.CodeAnalysis.Diagnostics;
10: 
11: namespace AnointedAutomation.Analyzers
12: {
13:     /// <summary>
14:     /// AA0022: MethodLengthAnalyzer.
15:     /// Reports methods that are too long based on line count.
16:     /// </summary>
17:     [DiagnosticAnalyzer(LanguageNames.CSharp)]
18:     public sealed class MethodLengthAnalyzer : DiagnosticAnalyzer
19:     {
20:         /// <summary>
21:         /// The maximum allowed line count. Default 80.
22:         /// </summary>
23:         public const string MaxLinesKey = "aa0022.max_lines";
24:         public const int DefaultMaxLines = 80;
25: 
26:         internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0022.md";
27: 
28:         internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
29:             id: DiagnosticIds.Rule22,
30:             title: "Method too long",
31:             messageFormat: "'{0}' has {1} lines of code; the maximum is {2}.",
32:             category: DiagnosticIds.Category,
33:             defaultSeverity: DiagnosticSeverity.Error,
34:             isEnabledByDefault: true,
35:             description: "A method, constructor, destructor, operator, conversion operator, property/indexer/event accessor, or top-level statement block contains more lines of code than the configured maximum (aa0022.max_lines, 80 by default). Reduce its length by extracting smaller methods."
36:         );
37: 
38:         public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);
39: 
40:         public override void Initialize(AnalysisContext context)
41:         {
42:             context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
43:             context.EnableConcurrentExecution();
44: 
45:             context.RegisterCompilationStartAction(startContext =>
46:             {
47:                 AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
48:                 startContext.RegisterSyntaxNodeAction(Visit(nodeContext, reader), 
49:                     SyntaxKind.MethodDeclaration,
50:                     SyntaxKind.ConstructorDeclaration,
51:                     SyntaxKind.DestructorDeclaration,
52:                     SyntaxKind.OperatorDeclaration,
53:                     SyntaxKind.ConversionOperatorDeclaration,
54:                     SyntaxKind.PropertyDeclaration,
55:                     SyntaxKind.IndexerDeclaration,
56:                     SyntaxKind.EventDeclaration,
57:                     SyntaxKind.AccessorDeclaration,
58:                     SyntaxKind.Block);
59:             });
60:         }
61: 
62:         private static void Visit(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
63:         {
64:             // Capture member identifier for diagnostics
65:             string? memberName = null;
66:             Location? memberLocation = null;
67: 
68:             switch (context.Node)
69:             {
70:                 case MethodDeclarationSyntax method:
71:                     memberName = method.Identifier.Text;
72:                     memberLocation = method.Identifier.GetLocation();
73:                     break;
74:                 case ConstructorDeclarationSyntax ctor:
75:                     memberName = ctor.Identifier.Text;
76:                     memberLocation = ctor.Identifier.GetLocation();
77:                     break;
78:                 case DestructorDeclarationSyntax destructor:
79:                     memberName = destructor.Identifier.Text;
80:                     memberLocation = destructor.Identifier.GetLocation();
81:                     break;
82:                 case OperatorDeclarationSyntax op:
83:                     memberName = op.Identifier.Text;
84:                     memberLocation = op.Identifier.GetLocation();
85:                     break;
86:                 case ConversionOperatorDeclarationSyntax conversion:
87:                     memberName = conversion.Identifier.Text;
88:                     memberLocation = conversion.Identifier.GetLocation();
89:                     break;
90:                 case PropertyDeclarationSyntax prop:
91:                     memberName = prop.Identifier.Text;
92:                     memberLocation = prop.Identifier.GetLocation();
93:                     break;
94:                 case IndexerDeclarationSyntax indexer:
95:                     memberName = indexer.Identifier.Text;
96:                     memberLocation = indexer.Identifier.GetLocation();
97:                     break;
98:                 case EventDeclarationSyntax ev:
99:                     memberName = ev.Identifier.Text;
100:                     memberLocation = ev.Identifier.GetLocation();
101:                     break;
102:                 case AccessorDeclarationSyntax accessor:
103:                     memberName = accessor.Identifier.Text;
104:                     memberLocation = accessor.Identifier.GetLocation();
105:                     break;
106:                 case BlockSyntax block:
107:                     // Top-level statements or statements within a block
108:                     // We'll handle length calculation for blocks
109:                     break;
110:                 default:
111:                     return;
112:             }
113: 
114:             // Compute line count for the member
115:             int lineCount = ComputeLineCount(context, memberName, memberLocation, reader);
116:             if (lineCount > GetMaxLines(reader))
117:             {
118:                 context.ReportDiagnostic(Diagnostic.Create(Rule, memberLocation, memberName, lineCount, GetMaxLines(reader)));
119:             }
120:         }
121: 
122:         private static int ComputeLineCount(SyntaxNodeAnalysisContext context, string? memberName, Location? memberLocation, AnalyzerOptionsReader reader)
123:         {
124:             // Determine the span of the member body
125:             var root = context.Node;
126:             var bodySpan = GetBodySpan(root);
127:             if (bodySpan == null)
128:             {
129:                 return 0;
130:             }
131: 
132:             // Get the text of the body
134:             string bodyText = bodySpan.GetText(context.CancellationToken).ToString();
135:             // Split into lines
136:             var lines = bodyText.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
137:             int count = 0;
138:             foreach (var line in lines)
139:             {
140:                 // Trim whitespace
141:                 var trimmed = line.Trim();
142:                 if (trimmed.Length == 0)
143:                     continue; // skip empty lines
144:                 // Check if line contains only comment (// or /* */)
145:                 if (IsCommentOnlyLine(trimmed))
146:                     continue;
147:                 count++;
148:             }
149:             return count;
150:         }
151: 
152:         private static TextSpan? GetBodySpan(SyntaxNode root)
153:         {
154:             // For methods, constructors, etc., get the body block.
155:             if (root is MethodDeclarationSyntax method)
156:             {
157:                 return method.Body.Span;
158:             }
159:             if (root is ConstructorDeclarationSyntax ctor)
160:             {
161:                 return ctor.Body.Span;
162:             }
163:             if (root is DestructorDeclarationSyntax destructor)
164:             {
165:                 return destructor.Body.Span;
166:             }
167:             if (root is OperatorDeclarationSyntax op)
168:             {
169:                 return op.Body.Span;
170:             }
171:             if (root is ConversionOperatorDeclarationSyntax conversion)
172:             {
173:                 return conversion.Body.Span;
174:             }
175:             if (root is PropertyDeclarationSyntax prop)
176:             {
177:                 return prop.Body.Span;
178:             }
179:             if (root is IndexerDeclarationSyntax indexer)
180:             {
181:                 return indexer.Body.Span;
182:             }
183:             if (root is EventDeclarationSyntax ev)
184:             {
185:                 return ev.Body.Span;
186:             }
187:             if (root is AccessorDeclarationSyntax accessor)
188:             {
189:                 return accessor.Body.Span;
189:             }
190:             if (root is BlockSyntax block)
191:             {
192:                 // For top-level statements or nested blocks, count statements in the block.
193:                 return block.Span;
194:             }
195:             // For other node kinds, no body to analyze.
196:             return null;
197:         }
198: 
199:         private static bool IsCommentOnlyLine(string line)
200:         {
201:             // Simple check: line starts with // or contains only /* */ (very naive)
202:             return line.Trim().StartsWith("//") || 
203:                    (line.Trim().StartsWith("/*") && line.Trim().EndsWith("*/")) ||
204:                    (line.Trim().StartsWith("//") && line.Contains("/*")) ||
205:                    (line.Trim().StartsWith("*/") && line.Contains("//"));
206:         }
207: 
208:         private static int GetMaxLines(AnalyzerOptionsReader reader)
209:         {
210:             return reader.GetInt(context: null, key: MaxLinesKey, defaultValue: DefaultMaxLines, min: 1, max: 1000);
211:         }
212:     }
213: }

(End of file - total 213 lines)

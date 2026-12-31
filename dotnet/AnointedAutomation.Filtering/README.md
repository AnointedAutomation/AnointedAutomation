# AnointedAutomation.Filtering

Typed filter trees for .NET. Build a field registry, validate a filter tree, and compile it to a predicate.

## Usage

```csharp
var registry = new FieldRegistry<MyType>();
registry.Register("Name", x => x.Name);
var compiler = new FilterCompiler<MyType>(registry);
var filter = compiler.Compile(root);
bool result = filter.Predicate(item);
```

Jesus is King ✝️
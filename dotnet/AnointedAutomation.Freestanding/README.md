# AnointedAutomation.Freestanding

Jesus is King ✝️

Freestanding C# subset contract and host-side validator: checked contracts for the documented patterns, not proven memory safety.

## Language contract

The freestanding subset supports explicit integer widths, unmanaged structs, locals, branches, loops and static calls. Overflow wraps (two's complement). Size and alignment: natural for primitives; structs use C# sequential layout.

### Supported types
`bool`, `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `nint`, `nuint`, enums over those, pointers to those, user structs whose fields are those (unmanaged, non-generic).

### Supported constructs
Static methods and non-virtual struct instance methods; parameters by value (primitives, pointers), `ref`, `in`, `out`; at most 6 parameters including `this`; locals; `if`/`else`, `while`, `do`, `for`, `break`, `continue`, `return`; arithmetic, bitwise, shift, comparison, logical operators, casts between supported types; field access; static fields of supported types with constant initializers.

### Diagnostics
| Id | Description |
|----|-------------|
| AA2001 | Boxing or conversion to object/interface |
| AA2002 | Lambda, anonymous method, local function capture, delegate |
| AA2003 | throw, try, catch, finally, using, lock |
| AA2004 | Reflection, typeof, GetType, dynamic |
| AA2005 | Implicit allocation |
| AA2006 | Unapproved external call |
| AA2007 | Unsupported type |
| AA2008 | Unsupported statement or expression |
| AA2009 | More than 6 parameters |
| AA2010 | Ownership validation error or suppressed ownership diagnostic |
| AA2011 | Zero or more than one EntryPoint, or bad signature |
| AA2012 | Virtual, abstract, interface or delegate invocation |
| AA2013 | Static constructor or non-constant static field initializer |

### Unsupported cases
Floating point, decimal, string, object, class, interface, generic type or method, by-value struct parameter or return (where applicable), switch, goto, iterator, async/await, ref local, ref return, checked, fixed, pattern matching, tuples, foreach, exceptions, reflection, implicit allocations, unapproved external calls.

## Installation

```bash
dotnet add package AnointedAutomation.Freestanding
```

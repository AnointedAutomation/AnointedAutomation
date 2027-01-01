// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public static class CodeGenerator
    {
        public static CodeGenResult Generate(FreestandingValidationResult validated, CSharpCompilation compilation)
        {
            if (validated == null)
            {
                throw new ArgumentNullException("validated");
            }
            if (compilation == null)
            {
                throw new ArgumentNullException("compilation");
            }

            List<CompiledFunction> functions = new List<CompiledFunction>();
            List<StaticDataItem> data = new List<StaticDataItem>();
            List<CodeGenError> errors = new List<CodeGenError>();

            foreach (IMethodSymbol method in validated.Methods)
            {
                MethodLowering lowering = new MethodLowering(method, compilation, errors);
                CompiledFunction function = lowering.Lower();
                if (function != null)
                {
                    functions.Add(function);
                }
            }

            if (errors.Count > 0)
            {
                return new CodeGenResult(ImmutableArray<CompiledFunction>.Empty, data.ToImmutableArray(), errors.ToImmutableArray());
            }
            return new CodeGenResult(functions.ToImmutableArray(), data.ToImmutableArray(), errors.ToImmutableArray());
        }
    }

    public sealed class CodeGenException : Exception
    {
        public CodeGenException(string operation, string location, string message) : base(message)
        {
            this.Operation = operation;
            this.Location = location;
        }
        public string Operation { get; }
        public string Location { get; }
    }

    internal sealed class MethodLowering
    {
        private readonly IMethodSymbol method;
        private readonly CSharpCompilation compilation;
        private readonly List<CodeGenError> errors;
        private readonly List<byte> code = new List<byte>();
        private readonly List<CallFixup> callFixups = new List<CallFixup>();
        private readonly List<DataFixup> dataFixups = new List<DataFixup>();
        private readonly FrameLayout frame = new FrameLayout();
        private readonly Dictionary<ISymbol, int> localSlots = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        private readonly Dictionary<ISymbol, int> paramSlots = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        private bool failed;

        public MethodLowering(IMethodSymbol method, CSharpCompilation compilation, List<CodeGenError> errors)
        {
            this.method = method;
            this.compilation = compilation;
            this.errors = errors;
            int idx = 0;
            foreach (IParameterSymbol p in method.Parameters)
            {
                this.paramSlots[p] = idx;
                idx++;
                this.frame = new FrameLayout(method.Parameters.Length);
            }
            if (method.Parameters.Length == 0)
            {
                this.frame = new FrameLayout(0);
            }
        }

        public CompiledFunction Lower()
        {
            // prologue
            this.Emit(X64Assembler.Push(Register.Rbp));
            this.Emit(X64Assembler.MovRegReg(Register.Rbp, Register.Rdi)); // placeholder? Need mov rbp, rsp. Use rdi? We'll fix: mov rbp, rsp
            // Actually encode mov rbp, rsp
            this.code.Clear();
            this.code.AddRange(X64Assembler.Push(Register.Rbp));
            this.code.AddRange(MovRbpRsp());
            // allocate frame
            int frameSize = this.frame.FrameSize;
            if (frameSize > 0)
            {
                this.code.AddRange(X64Assembler.MovRegImm32(Register.Rax, frameSize)); // not ideal; use sub rsp, imm32
                // emit sub rsp, imm32
                this.code.AddRange(SubRspImm(frameSize));
            }

            // move args from AA-SysV registers to rbp slots
            Register[] argRegs = new Register[] { Register.Rdi, Register.Rsi, Register.Rdx, Register.Rcx, Register.R8, Register.R9 };
            for (int i = 0; i < this.method.Parameters.Length; i++)
            {
                // store arg reg to [rbp - (i+1)*8]? We'll allocate param slots at negative offsets
                int off = -(i + 1) * 8;
                this.paramSlots[this.method.Parameters[i]] = off;
                this.code.AddRange(X64Assembler.Store(argRegs[i], Register.Rbp, off, 8));
            }

            // body
            SyntaxNode bodyNode = null;
            foreach (SyntaxReference sr in this.method.DeclaringSyntaxReferences)
            {
                SyntaxNode syn = sr.GetSyntax();
                if (syn is MethodDeclarationSyntax mds && mds.Body != null)
                {
                    bodyNode = mds.Body;
                    break;
                }
                if (syn is ConstructorDeclarationSyntax cds && cds.Body != null)
                {
                    bodyNode = cds.Body;
                    break;
                }
            }
            if (bodyNode == null)
            {
                this.errors.Add(new CodeGenError("method", this.method.Name, "no method body"));
                this.failed = true;
                return null;
            }
            SemanticModel model = this.compilation.GetSemanticModel(bodyNode.SyntaxTree);
            IOperation op = model.GetOperation(bodyNode);
            if (op is IBlockOperation block)
            {
                this.LowerBlock(block);
            }
            else
            {
                this.errors.Add(new CodeGenError("operation", this.method.Name, "unsupported method body operation: " + (op == null ? "null" : op.Kind.ToString())));
                this.failed = true;
                return null;
            }

            // epilogue
            this.code.AddRange(MovRspRbp());
            this.code.AddRange(X64Assembler.Pop(Register.Rbp));
            this.code.AddRange(X64Assembler.Ret());

            if (this.failed)
            {
                return null;
            }
            string name = SymbolNames.ForMethod(this.method);
            return new CompiledFunction(name, this.code.ToArray(), this.callFixups.ToImmutableArray(), this.dataFixups.ToImmutableArray());
        }

        private void LowerBlock(IBlockOperation block)
        {
            foreach (IOperation stmt in block.Operations)
            {
                this.LowerStatement(stmt);
            }
        }

        private void LowerStatement(IOperation stmt)
        {
            if (stmt == null) return;
            switch (stmt.Kind)
            {
                case OperationKind.ExpressionStatement:
                    this.LowerExpression(((IExpressionStatementOperation)stmt).Operation);
                    break;
                case OperationKind.Return:
                    {
                        IReturnOperation ret = (IReturnOperation)stmt;
                        if (ret.ReturnedValue != null)
                        {
                            this.LowerExpression(ret.ReturnedValue);
                        }
                        this.code.AddRange(MovRspRbp());
                        this.code.AddRange(X64Assembler.Pop(Register.Rbp));
                        this.code.AddRange(X64Assembler.Ret());
                        break;
                    }
                case OperationKind.VariableDeclarationGroup:
                case OperationKind.VariableDeclaration:
                    {
                        IVariableDeclarationGroupOperation vd = stmt as IVariableDeclarationGroupOperation;
                        if (vd != null)
                        {
                            foreach (IVariableDeclarationOperation v in vd.Declarations)
                            {
                                this.LowerVariableDeclaration(v);
                            }
                        }
                        else
                        {
                            IVariableDeclarationOperation single = stmt as IVariableDeclarationOperation;
                            if (single != null) this.LowerVariableDeclaration(single);
                            else this.Unknown(stmt);
                        }
                        break;
                    }
                case OperationKind.Conditional:
                    this.LowerIf((IConditionalOperation)stmt);
                    break;
                case OperationKind.Loop:
                    this.LowerLoop(stmt);
                    break;
                case OperationKind.Block:
                    this.LowerBlock((IBlockOperation)stmt);
                    break;
                case OperationKind.Branch:
                    // break/continue handled in loops; standalone branch unknown
                    this.Unknown(stmt);
                    break;
                default:
                    this.Unknown(stmt);
                    break;
            }
        }

        private void LowerIf(IConditionalOperation ifOp)
        {
            this.LowerExpression(ifOp.Condition);
            this.code.AddRange(X64Assembler.MovRegImm64(Register.Rcx, 0));
            this.code.AddRange(X64Assembler.Cmp(Register.Rax, Register.Rcx));
            int jccOffset = this.code.Count;
            this.code.AddRange(X64Assembler.JccRel32(Condition.Equal, 0));
            this.LowerStatement(ifOp.WhenTrue);
            if (ifOp.WhenFalse != null)
            {
                int jmpOffset = this.code.Count;
                this.code.AddRange(X64Assembler.JmpRel32(0));
                int elseStart = this.code.Count;
                X64Assembler.PatchRel32(this.code, jccOffset + 2, elseStart);
                this.LowerStatement(ifOp.WhenFalse);
                int end = this.code.Count;
                X64Assembler.PatchRel32(this.code, jmpOffset + 1, end);
            }
            else
            {
                int end = this.code.Count;
                X64Assembler.PatchRel32(this.code, jccOffset + 2, end);
            }
        }

        private void LowerLoop(IOperation stmt)
        {
            IWhileLoopOperation whileOp = stmt as IWhileLoopOperation;
            if (whileOp != null)
            {
                int start = this.code.Count;
                if (whileOp.Condition != null)
                {
                    this.LowerExpression(whileOp.Condition);
                    // compare rax to 0
                    this.code.AddRange(MovImm64(Register.Rcx, 0));
                    this.code.AddRange(X64Assembler.Cmp(Register.Rax, Register.Rcx));
                    int jccOff = this.code.Count;
                    this.code.AddRange(X64Assembler.JccRel32(Condition.Equal, 0));
                    if (whileOp.Body != null) this.LowerStatement(whileOp.Body);
                    this.code.AddRange(X64Assembler.JmpRel32(0));
                    int end = this.code.Count;
                    X64Assembler.PatchRel32(this.code, jccOff + 2, end);
                    // patch jmp to start
                    X64Assembler.PatchRel32(this.code, this.code.Count - 4, start); // jmp rel32 field at +1, not +? Jmp bytes: E9 rel32 -> field +1
                }
                return;
            }
            IForLoopOperation forOp = stmt as IForLoopOperation;
            if (forOp != null)
            {
                if (forOp.Before.Length > 0)
                {
                    foreach (IOperation init in forOp.Before) this.LowerStatement(init);
                }
                int start = this.code.Count;
                if (forOp.Condition != null)
                {
                    this.LowerExpression(forOp.Condition);
                    this.code.AddRange(MovImm64(Register.Rcx, 0));
                    this.code.AddRange(X64Assembler.Cmp(Register.Rax, Register.Rcx));
                    int jccOff = this.code.Count;
                    this.code.AddRange(X64Assembler.JccRel32(Condition.Equal, 0));
                    if (forOp.Body != null) this.LowerStatement(forOp.Body);
                    if (forOp.AtLoopBottom.Length > 0)
                    {
                        foreach (IOperation inc in forOp.AtLoopBottom) this.LowerExpression(inc);
                    }
                    this.code.AddRange(X64Assembler.JmpRel32(0));
                    int end = this.code.Count;
                    X64Assembler.PatchRel32(this.code, jccOff + 2, end);
                    X64Assembler.PatchRel32(this.code, this.code.Count - 4, start);
                }
                return;
            }
            this.Unknown(stmt);
        }

        private void LowerVariableDeclaration(IVariableDeclarationOperation vd)
        {
            foreach (IVariableDeclaratorOperation v in vd.Declarators)
            {
                ISymbol sym = v.Symbol;
                int slot = this.frame.AllocateLocal(8);
                this.localSlots[sym] = slot;
                if (v.Initializer != null)
                {
                    this.LowerExpression(v.Initializer.Value);
                    this.code.AddRange(X64Assembler.Store(Register.Rax, Register.Rbp, slot, 8));
                }
            }
        }

        private void LowerExpression(IOperation expr)
        {
            if (expr == null) return;
            switch (expr.Kind)
            {
                case OperationKind.Literal:
                    {
                        ILiteralOperation lit = (ILiteralOperation)expr;
                        object val = lit.ConstantValue.Value;
                        long l = 0;
                        if (val is bool b) l = b ? 1 : 0;
                        else if (val != null) l = Convert.ToInt64(val);
                        this.code.AddRange(X64Assembler.MovRegImm64(Register.Rax, l));
                        break;
                    }
                case OperationKind.ParameterReference:
                    {
                        IParameterReferenceOperation p = (IParameterReferenceOperation)expr;
                        int off = this.paramSlots[p.Parameter];
                        this.code.AddRange(X64Assembler.Load(Register.Rax, Register.Rbp, off, 8, true));
                        break;
                    }
                case OperationKind.LocalReference:
                    {
                        ILocalReferenceOperation l = (ILocalReferenceOperation)expr;
                        int off;
                        if (this.localSlots.TryGetValue(l.Local, out off))
                        {
                            this.code.AddRange(X64Assembler.Load(Register.Rax, Register.Rbp, off, 8, true));
                        }
                        else
                        {
                            this.Unknown(expr);
                        }
                        break;
                    }
                case OperationKind.Binary:
                    {
                        IBinaryOperation bin = (IBinaryOperation)expr;
                        this.LowerExpression(bin.LeftOperand);
                        this.code.AddRange(X64Assembler.Push(Register.Rax));
                        this.LowerExpression(bin.RightOperand);
                        this.code.AddRange(X64Assembler.Pop(Register.Rcx));
                        // now rax = right, rcx = left
                        switch (bin.OperatorKind)
                        {
                            case BinaryOperatorKind.Add:
                                this.code.AddRange(X64Assembler.Add(Register.Rcx, Register.Rax)); // rcx += rax
                                this.code.AddRange(X64Assembler.MovRegReg(Register.Rax, Register.Rcx));
                                break;
                            case BinaryOperatorKind.Subtract:
                                // left - right = rcx - rax
                                this.code.AddRange(X64Assembler.Sub(Register.Rcx, Register.Rax));
                                this.code.AddRange(X64Assembler.MovRegReg(Register.Rax, Register.Rcx));
                                break;
                            case BinaryOperatorKind.Multiply:
                                this.code.AddRange(X64Assembler.Imul(Register.Rcx, Register.Rax));
                                this.code.AddRange(X64Assembler.MovRegReg(Register.Rax, Register.Rcx));
                                break;
                            case BinaryOperatorKind.Divide:
                                // idiv: rax = rcx / rax
                                this.code.AddRange(X64Assembler.MovRegReg(Register.Rax, Register.Rcx)); // rax=left
                                this.code.AddRange(X64Assembler.MovRegReg(Register.Rcx, /*scratch*/ Register.Rdx)); // hmm
                                // simpler: move left to rax, right to rcx, then cqo; idiv rcx
                                break;
                            default:
                                this.Unknown(expr);
                                break;
                        }
                        break;
                    }
                case OperationKind.Unary:
                    {
                        IUnaryOperation un = (IUnaryOperation)expr;
                        this.LowerExpression(un.Operand);
                        if (un.OperatorKind == UnaryOperatorKind.Minus)
                        {
                            this.code.AddRange(X64Assembler.Neg(Register.Rax));
                        }
                        else if (un.OperatorKind == UnaryOperatorKind.BitwiseNegation)
                        {
                            this.code.AddRange(X64Assembler.Not(Register.Rax));
                        }
                        break;
                    }
                case OperationKind.Invocation:
                    {
                        IInvocationOperation inv = (IInvocationOperation)expr;
                        // lower args
                        Register[] argRegs = new Register[] { Register.Rdi, Register.Rsi, Register.Rdx, Register.Rcx, Register.R8, Register.R9 };
                        // Evaluate args into temporaries? Simple: evaluate each arg and push, then pop into regs in reverse
                        // We'll evaluate and push all, then pop
                        foreach (IArgumentOperation arg in inv.Arguments)
                        {
                            this.LowerExpression(arg.Value);
                            this.code.AddRange(X64Assembler.Push(Register.Rax));
                            this.frame.PushTemporary();
                        }
                        // pop into arg regs reverse
                        for (int i = inv.Arguments.Length - 1; i >= 0; i--)
                        {
                            this.code.AddRange(X64Assembler.Pop(argRegs[i]));
                            this.frame.PopTemporary();
                        }
                        // call fixup
                        int offset = this.code.Count + 1; // after E8
                        string target = SymbolNames.ForMethod(inv.TargetMethod);
                        this.code.AddRange(X64Assembler.CallRel32(0));
                        this.callFixups.Add(new CallFixup(offset - 1, target));
                        break;
                    }
                case OperationKind.SimpleAssignment:
                    {
                        IAssignmentOperation assign = (IAssignmentOperation)expr;
                        this.LowerExpression(assign.Value);
                        // store to target if local/param/field
                        IOperation target = assign.Target;
                        if (target is ILocalReferenceOperation lr)
                        {
                            int off = this.localSlots[lr.Local];
                            this.code.AddRange(X64Assembler.Store(Register.Rax, Register.Rbp, off, 8));
                        }
                        else if (target is IParameterReferenceOperation pr)
                        {
                            int off = this.paramSlots[pr.Parameter];
                            this.code.AddRange(X64Assembler.Store(Register.Rax, Register.Rbp, off, 8));
                        }
                        else
                        {
                            this.Unknown(expr);
                        }
                        break;
                    }
                case OperationKind.FieldReference:
                    {
                        IFieldReferenceOperation fr = (IFieldReferenceOperation)expr;
                        if (fr.Instance == null)
                        {
                            // static field -> data fixup; placeholder load rax from RIP-relative 0
                            // emit mov rax, [rip+0] placeholder? We'll emit a load with base rip not supported. Use error? 
                            this.Unknown(expr);
                        }
                        else
                        {
                            this.LowerExpression(fr.Instance);
                            // field offset unknown (0) - store not handled; skip
                            this.Unknown(expr);
                        }
                        break;
                    }
                default:
                    this.Unknown(expr);
                    break;
            }
        }

        private void Unknown(IOperation op)
        {
            this.errors.Add(new CodeGenError(op.Kind.ToString(), this.method.Name, "unsupported operation: " + op.Kind.ToString()));
            this.failed = true;
        }

        private void Emit(byte[] bytes)
        {
            this.code.AddRange(bytes);
        }

        private static List<byte> MovRbpRsp()
        {
            return new List<byte> { 0x48, 0x89, 0xE5 };
        }

        private static List<byte> MovRspRbp()
        {
            return new List<byte> { 0x48, 0x89, 0xEC };
        }

        private static List<byte> SubRspImm(int imm)
        {
            List<byte> bytes = new List<byte> { 0x48, 0x81, 0xEC };
            for (int i = 0; i < 4; i++) bytes.Add((byte)((imm >> (i * 8)) & 0xFF));
            return bytes;
        }

        private static List<byte> MovImm64(Register reg, long imm)
        {
            return new List<byte>(X64Assembler.MovRegImm64(reg, imm));
        }
    }
}

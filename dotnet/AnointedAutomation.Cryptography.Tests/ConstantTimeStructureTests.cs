// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the constant-time structure claim by reading the IL of every method marked <c>[SecretDependent]</c> and
    /// rejecting a switch or a conditional branch, except that a loop may branch on its integer counter.
    /// </summary>
    public class ConstantTimeStructureTests
    {
        private static readonly HashSet<OpCode> IntegerConstants = new HashSet<OpCode>
        {
            OpCodes.Ldc_I4_0,
            OpCodes.Ldc_I4_1,
            OpCodes.Ldc_I4_2,
            OpCodes.Ldc_I4_3,
            OpCodes.Ldc_I4_4,
            OpCodes.Ldc_I4_5,
            OpCodes.Ldc_I4_6,
            OpCodes.Ldc_I4_7,
            OpCodes.Ldc_I4_8,
            OpCodes.Ldc_I4_M1,
            OpCodes.Ldc_I4_S,
            OpCodes.Ldc_I4
        };

        private static readonly string[] LoopMethods =
        {
            "AgreeCore",
            "ScalarMultiplyCore",
            "Carry",
            "Invert",
            "PowSqrtExponent",
            "Reduce",
            "MultiplyAdd",
            "MultiplyWide",
            "Multiply",
            "MultiplyBase",
            "Read",
            "Write",
            "ConditionalSubtract",
        };

        /// <summary>
        /// Proves that every marked method is free of switch and data branches: only a loop counter comparison is
        /// allowed, and only inside the methods named in <see cref="LoopMethods"/>.
        /// </summary>
        [Fact]
        public void MarkedMethods_ContainOnlyLoopCounterBranches()
        {
            // Arrange
            Assembly assembly = typeof(X25519).Assembly;
            List<string> violations = new List<string>();
            int marked = 0;

            // Act
            foreach (Type type in assembly.GetTypes())
            {
                BindingFlags methodFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
                MethodInfo[] methods = type.GetMethods(methodFlags);
                foreach (MethodInfo method in methods)
                {
                    if (method.GetCustomAttributes(typeof(SecretDependentAttribute), false).Length == 0)
                    {
                        continue;
                    }

                    marked++;
                    MethodBody? body = method.GetMethodBody();
                    byte[]? il = null;
                    if (body != null)
                    {
                        il = body.GetILAsByteArray();
                    }
                    if (il == null)
                    {
                        violations.Add(type.Name + "." + method.Name + " has no IL body.");
                        continue;
                    }

                    bool loopMethod = Array.IndexOf(LoopMethods, method.Name) >= 0;
                    Inspect(method, il, loopMethod, violations);
                }
            }

            // Assert
            Assert.True(marked >= 20, "Only " + marked + " methods are marked [SecretDependent].");
            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }

        private static List<Instruction> Decode(byte[] il)
        {
            List<Instruction> instructions = new List<Instruction>();
            int offset = 0;
            while (offset < il.Length)
            {
                int start = offset;
                OpCode opcode;
                byte first = il[offset];
                offset++;
                if (first == 0xfe)
                {
                    if (offset >= il.Length)
                    {
                        throw new InvalidOperationException("Truncated two byte opcode.");
                    }

                    short value = unchecked((short)(0xfe00 | il[offset]));
                    offset++;
                    opcode = Lookup(value);
                }
                else
                {
                    opcode = Lookup(first);
                }

                int operandStart = offset;
                int size = OperandSize(opcode.OperandType, il, offset);
                offset += size;
                int target = -1;
                if (opcode.OperandType == OperandType.ShortInlineBrTarget)
                {
                    target = offset + (sbyte)il[operandStart];
                }
                else if (opcode.OperandType == OperandType.InlineBrTarget)
                {
                    target = offset + BitConverter.ToInt32(il, operandStart);
                }

                instructions.Add(new Instruction(start, opcode, target));
            }

            return instructions;
        }

        private static bool HasLoopComparison(List<Instruction> instructions, int branchIndex)
        {
            int earliest = branchIndex - 8;
            if (earliest < 2)
            {
                earliest = 2;
            }

            for (int index = branchIndex - 1; index >= earliest; index--)
            {
                OpCode opcode = instructions[index].Opcode;
                bool comparison = opcode == OpCodes.Clt || opcode == OpCodes.Clt_Un || opcode == OpCodes.Cgt || opcode == OpCodes.Cgt_Un || opcode == OpCodes.Ceq;
                if (comparison && IsIntLocalLoad(instructions[index - 2]) && IsIntConstant(instructions[index - 1]))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Inspect(MethodInfo method, byte[] il, bool loopMethod, List<string> violations)
        {
            List<Instruction> instructions = Decode(il);
            for (int index = 0; index < instructions.Count; index++)
            {
                Instruction instruction = instructions[index];
                if (instruction.Opcode == OpCodes.Switch)
                {
                    violations.Add(method.Name + " at IL_" + instruction.Offset.ToString("x4", System.Globalization.CultureInfo.InvariantCulture) + " contains a switch.");
                    continue;
                }

                if (instruction.Opcode.FlowControl != FlowControl.Cond_Branch)
                {
                    continue;
                }

                if (loopMethod && IsLoopBranch(instructions, index, instruction))
                {
                    continue;
                }

                violations.Add(method.Name + " at IL_" + instruction.Offset.ToString("x4", System.Globalization.CultureInfo.InvariantCulture) + " contains the conditional branch " + instruction.Opcode.Name + ".");
            }
        }

        private static bool IsIntConstant(Instruction instruction)
        {
            return IntegerConstants.Contains(instruction.Opcode);
        }

        private static bool IsIntLocalLoad(Instruction instruction)
        {
            OpCode opcode = instruction.Opcode;
            if (opcode == OpCodes.Ldloc_0 || opcode == OpCodes.Ldloc_1 || opcode == OpCodes.Ldloc_2 || opcode == OpCodes.Ldloc_3)
            {
                return true;
            }

            return opcode == OpCodes.Ldloc_S || opcode == OpCodes.Ldloc;
        }

        private static bool IsLoopBranch(List<Instruction> instructions, int branchIndex, Instruction branch)
        {
            if (branch.TargetOffset < 0 || branch.TargetOffset >= branch.Offset)
            {
                return false;
            }

            if (branchIndex >= 2)
            {
                Instruction second = instructions[branchIndex - 1];
                Instruction first = instructions[branchIndex - 2];
                if ((IsIntLocalLoad(first) && IsIntConstant(second)) || (IsIntLocalLoad(second) && IsIntConstant(first)))
                {
                    return true;
                }
            }

            return HasLoopComparison(instructions, branchIndex);
        }

        private static OpCode Lookup(short value)
        {
            foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                bool isOpCode = field.FieldType == typeof(OpCode);
                if (isOpCode)
                {
                    OpCode candidate = (OpCode)field.GetValue(null)!;
                    if (candidate.Value == value)
                    {
                        return candidate;
                    }
                }
            }

            throw new InvalidOperationException("Unknown opcode 0x" + value.ToString("x4", System.Globalization.CultureInfo.InvariantCulture) + ".");
        }

        private static int OperandSize(OperandType operandType, byte[] il, int offset)
        {
            if (operandType == OperandType.InlineNone)
            {
                return 0;
            }

            if (operandType == OperandType.ShortInlineI || operandType == OperandType.ShortInlineVar || operandType == OperandType.ShortInlineBrTarget)
            {
                return 1;
            }

            if (operandType == OperandType.InlineVar)
            {
                return 2;
            }

            if (operandType == OperandType.InlineI8 || operandType == OperandType.InlineR)
            {
                return 8;
            }

            if (operandType == OperandType.InlineSwitch)
            {
                int count = BitConverter.ToInt32(il, offset);
                return 4 + (count * 4);
            }

            return 4;
        }

        private sealed class Instruction
        {
            internal Instruction(int offset, OpCode opcode, int targetOffset)
            {
                Offset = offset;
                Opcode = opcode;
                TargetOffset = targetOffset;
            }

            internal int Offset { get; }

            internal OpCode Opcode { get; }

            internal int TargetOffset { get; }
        }
    }
}

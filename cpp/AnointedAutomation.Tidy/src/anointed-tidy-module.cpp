#include "AnointedTidyModule.h"
#include <clang/AST/AST.h>
#include <clang/AST/ASTContext.h>
#include <clang/AST/RecursiveASTVisitor.h>
#include <clang/AST/Matchers.h>
#include <clang/Basic/Diagnostic.h>
#include <clang/Basic/SourceManager.h>
#include <clang/Tidy/TidyModule.h>
#include <clang/Tidy/TidyOptions.h>
#include <clang/Lex/Lexer.h>
#include <llvm/ADT/StringRef.h>
#include <llvm/Support/Error.h>
#include <functional>
#include <vector>
#include <string>

using namespace clang;
using namespace clang::tidy;

namespace {

class AAC0005_CatchMustLogOrRethrowVisitor : public RecursiveASTVisitor<AAC0005_CatchMustLogOrRethrowVisitor> {
public:
    explicit AAC0005_CatchMustLogOrRethrowVisitor(TidyContext *Context) : TidyContext(Context) {}

    bool VisitCatchStmt(CatchStmt *CS) {
        if (CS->getHandlerBlock()->empty()) {
            Diagnose(CS, "empty catch block");
            return true;
        }

        bool hasLoggingOrRethrow = false;
        for (auto *Stmt : *CS->getHandlerBlock()) {
            if (auto *CallExpr = dyn_cast<CallExpr>(Stmt)) {
                if (CallExpr->getDirectCallee()) {
                    auto *FuncDecl = CallExpr->getDirectCallee()->getDecl();
                    if (FuncDecl && isa<FunctionDecl>(FuncDecl)) {
                        auto *FD = cast<FunctionDecl>(FuncDecl);
                        if (FD->getName().startswith("LOG") || FD->getName() == "log") {
                            hasLoggingOrRethrow = true;
                            break;
                        }
                    }
                }
            } else if (isa<RethrowExpr>(Stmt)) {
                hasLoggingOrRethrow = true;
                break;
            }
        }

        if (!hasLoggingOrRethrow) {
            Diagnose(CS, "catch block must call a logging function or rethrow");
        }
        return true;
    }

private:
    void Diagnose(CatchStmt *CS, StringRef Message) {
        DiagnosticBuilder DB = TidyContext->getBuilder()->BeginDiag(
            CS->getBeginLoc(), clang::DiagnosticsEngine::ERR, "AAC0005");
        DB->AddNote(CS->getBeginLoc(), Message);
        DB->EndDiag();
    }

    TidyContext *TidyContext;
};

} // namespace

namespace clang::tidy {

class AAC0005Check : public ClangTidyCheck {
public:
    AAC0005Check(StringRef Name, TidyModule *Module)
        : ClangTidyCheck(Name, Module) {}

    void registerMatchers() override {
        registerMatcher(catchStmt(hasBody()), this);
    }

    void check(const MatchFinder::MatchResult &Result) override {
        auto *CS = Result.Nodes.getNodeAs<clang::CatchStmt>("catch");
        if (!CS) return;

        bool HasLoggingOrRethrow = false;
        for (const auto *Stmt : *CS->getHandlerBlock()) {
            if (const CallExpr *CE = dyn_cast<CallExpr>(Stmt)) {
                if (CE->getDirectCallee()) {
                    auto *FD = CE->getDirectCallee()->getDecl();
                    if (FD && isa<FunctionDecl>(FD)) {
                        auto *FunctionDecl = cast<FunctionDecl>(FD);
                        if (FunctionDecl->getName().startswith("LOG") ||
                            FunctionDecl->getName() == "log") {
                            HasLoggingOrRethrow = true;
                            break;
                        }
                    }
                }
            } else if (const RethrowExpr *RE = dyn_cast<RethrowExpr>(Stmt)) {
                HasLoggingOrRethrow = true;
                break;
            }
        }

        if (!HasLoggingOrRethrow) {
            diag(Result, "AAC0005: every catch block must call a logging function or rethrow");
        }
    }
};

} // namespace clang::tidy

namespace {

class AAC0006_NoEmptyCatchVisitor : public RecursiveASTVisitor<AAC0006_NoEmptyCatchVisitor> {
public:
    explicit AAC0006_NoEmptyCatchVisitor(TidyContext *Context) : TidyContext(Context) {}

    bool VisitCatchStmt(CatchStmt *CS) {
        if (CS->getHandlerBlock()->empty()) {
            Diagnose(CS, "empty catch block including catch (...) {}");
            return true;
        }
        return true;
    }

private:
    void Diagnose(CatchStmt *CS, StringRef Message) {
        DiagnosticBuilder DB = TidyContext->getBuilder()->BeginDiag(
            CS->getBeginLoc(), clang::DiagnosticsEngine::ERR, "AAC0006");
        DB->AddNote(CS->getBeginLoc(), Message);
        DB->EndDiag();
    }

    TidyContext *TidyContext;
};

} // namespace

namespace clang::tidy {

class AAC0006Check : public ClangTidyCheck {
public:
    AAC0006Check(StringRef Name, TidyModule *Module)
        : ClangTidyCheck(Name, Module) {}

    void registerMatchers() override {
        registerMatcher(catchStmt(), this);
    }

    void check(const MatchFinder::MatchResult &Result) override {
        auto *CS = Result.Nodes.getNodeAs<clang::CatchStmt>("catch");
        if (!CS) return;

        if (CS->getHandlerBlock()->empty()) {
            diag(Result, "AAC0006: empty catch block is not allowed, including catch (...) {}");
        }
    }
};

} // namespace clang::tidy

// Module entry point
extern "C" LLVM_ATTRIBUTE_WEAK clang::tidy::ClangTidyModule *
createAnointedTidyModule(clang::tidy::TidyModule *Module) {
    auto *Mod = new clang::tidy::ClangTidyModule();
    Mod->addCheck<clang::tidy::AAC0005Check>("anointed-catch-must-log");
    Mod->addCheck<clang::tidy::AAC0006Check>("anointed-no-empty-catch");
    return Mod;
}
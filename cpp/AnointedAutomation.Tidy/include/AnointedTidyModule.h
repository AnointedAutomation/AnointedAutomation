#pragma once

#include <clang/AST/RecursiveASTVisitor.h>
#include <clang/AST/Matchers.h>
#include <clang/Tidy/TidyCheck.h>
#include <clang/Tidy/ClangTidyCheck.h>
#include <clang/Tidy/ClangTidyModule.h>

namespace clang::tidy {

class AAC0005Check : public ClangTidyCheck {
public:
    AAC0005Check(StringRef Name, TidyModule *Module);
    ~AAC0005Check() override = default;

    void registerMatchers() override;
    void check(const MatchFinder::MatchResult &Result) override;

    static std::unique_ptr<ClangTidyCheck> create(StringRef Name, TidyModule *Module) {
        return std::make_unique<AAC0005Check>(Name, Module);
    }
};

class AAC0006Check : public ClangTidyCheck {
public:
    AAC0006Check(StringRef Name, TidyModule *Module);
    ~AAC0006Check() override = default;

    void registerMatchers() override;
    void check(const MatchFinder::MatchResult &Result) override;

    static std::unique_ptr<ClangTidyCheck> create(StringRef Name, TidyModule *Module) {
        return std::make_unique<AAC0006Check>(Name, Module);
    }
};

} // namespace clang::tidy
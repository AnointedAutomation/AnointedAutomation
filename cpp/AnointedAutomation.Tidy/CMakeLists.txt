cmake_minimum_required(VERSION 3.15)
project(AnointedAutomation.Tidy VERSION 0.1.0 LANGUAGES CXX)

find_package(Clang REQUIRED CONFIG)

set(LLVM_MAJOR_VERSION "${CMAKE_CXX_CLANG_TIDY_VERSION_MAJOR}")
message(STATUS "Using Clang/Tidy version: ${LLVM_MAJOR_VERSION}")

add_library(anointed-tidy SHARED
    src/anointed-tidy-module.cpp
)

target_include_directories(anointed-tidy PUBLIC
    $<BUILD_INTERFACE:${CMAKE_CURRENT_SOURCE_DIR}/include>
    $<INSTALL_INTERFACE:include>
)

if(APPLE)
    set_target_properties(anointed-tidy PROPERTIES
        CXX_VISIBILITY_PRESET hidden
        VISIBILITY_INLINES_HIDDEN ON
    )
endif()

install(TARGETS anointed-tidy
    LIBRARY DESTINATION lib/clang/${LLVM_MAJOR_VERSION}/tidy
)
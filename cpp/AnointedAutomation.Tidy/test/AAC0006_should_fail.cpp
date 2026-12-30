// Test AAC0006: empty catch block - should trigger error
#include <cstdio>

void foo() {
  try {
    int x = 1;
  } catch (...) {
  }
}
// Test AAC0005: catch block without logging or rethrow - should trigger error
#include <cstdio>

void foo() {
  try {
    int x = 1;
  } catch (...) {
  }
}
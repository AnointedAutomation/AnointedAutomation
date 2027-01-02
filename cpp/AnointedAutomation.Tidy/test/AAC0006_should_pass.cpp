// Test AAC0006: catch block with body - should pass
#include <cstdio>

void foo() {
  try {
    int x = 1;
  } catch (int e) {
    (void)e;
  }
}
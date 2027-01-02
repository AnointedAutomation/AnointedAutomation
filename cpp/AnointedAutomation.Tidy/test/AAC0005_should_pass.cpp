// Test AAC0005: catch block with logging function
#include <cstdio>

void foo() {
  try {
    int x = 1;
  } catch (...) {
    LOG("caught");
  }
}
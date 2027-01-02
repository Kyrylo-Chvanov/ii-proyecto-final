cmake_minimum_required(VERSION 3.22)
project(whisper_unity LANGUAGES C CXX)

include(FetchContent)

set(WHISPER_BUILD_TESTS OFF CACHE BOOL "" FORCE)
set(WHISPER_BUILD_EXAMPLES OFF CACHE BOOL "" FORCE)
set(WHISPER_BUILD_SERVER OFF CACHE BOOL "" FORCE)
set(BUILD_SHARED_LIBS OFF CACHE BOOL "" FORCE)
set(GGML_OPENMP OFF CACHE BOOL "" FORCE)
set(GGML_NATIVE OFF CACHE BOOL "" FORCE)

FetchContent_Declare(
  whisper_cpp
  GIT_REPOSITORY https://github.com/ggml-org/whisper.cpp.git
  GIT_TAG v1.9.6
  GIT_SHALLOW TRUE
)
FetchContent_MakeAvailable(whisper_cpp)

add_library(whisper_unity SHARED whisper_unity.cpp)
target_compile_features(whisper_unity PRIVATE cxx_std_17)
target_include_directories(whisper_unity PRIVATE "${whisper_cpp_SOURCE_DIR}/include")
target_link_libraries(whisper_unity PRIVATE whisper c++_shared)

set_target_properties(whisper_unity PROPERTIES
  CXX_VISIBILITY_PRESET hidden
  VISIBILITY_INLINES_HIDDEN YES
  LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/out"
)

foreach(configuration DEBUG RELEASE RELWITHDEBINFO MINSIZEREL)
  set_target_properties(whisper_unity PROPERTIES
    LIBRARY_OUTPUT_DIRECTORY_${configuration} "${CMAKE_BINARY_DIR}/out"
  )
endforeach()

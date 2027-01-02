#include "whisper.h"

#include <algorithm>
#include <cstring>

extern "C" {

__attribute__((visibility("default")))
void* whisper_unity_create(const char* model_path) {
  if (model_path == nullptr || model_path[0] == '\0') {
    return nullptr;
  }

  whisper_context_params context_params = whisper_context_default_params();
  context_params.use_gpu = false;
  return whisper_init_from_file_with_params(model_path, context_params);
}

__attribute__((visibility("default")))
int whisper_unity_transcribe(
  void* opaque_context,
  const float* samples,
  int sample_count,
  int thread_count,
  char* output,
  int output_capacity
) {
  if (opaque_context == nullptr || samples == nullptr || sample_count <= 0 ||
      output == nullptr || output_capacity <= 0) {
    return -1;
  }

  auto* context = static_cast<whisper_context*>(opaque_context);
  whisper_full_params params = whisper_full_default_params(WHISPER_SAMPLING_GREEDY);
  params.n_threads = std::max(1, thread_count);
  params.language = "es";
  params.translate = false;
  params.no_context = true;
  params.print_realtime = false;
  params.print_progress = false;
  params.print_timestamps = false;
  params.print_special = false;

  if (whisper_full(context, params, samples, sample_count) != 0) {
    return -2;
  }

  int written = 0;
  const int segment_count = whisper_full_n_segments(context);
  for (int segment = 0; segment < segment_count; ++segment) {
    const char* text = whisper_full_get_segment_text(context, segment);
    if (text == nullptr) {
      continue;
    }

    const int text_length = static_cast<int>(std::strlen(text));
    const int remaining = output_capacity - written - 1;
    if (text_length > remaining) {
      output[0] = '\0';
      return -3;
    }

    std::memcpy(output + written, text, text_length);
    written += text_length;
  }

  output[written] = '\0';
  return written;
}

__attribute__((visibility("default")))
void whisper_unity_destroy(void* context) {
  if (context != nullptr) {
    whisper_free(static_cast<whisper_context*>(context));
  }
}

}

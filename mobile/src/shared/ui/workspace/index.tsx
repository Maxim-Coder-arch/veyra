import { Pressable, Text, View } from "react-native";

import { ApiError } from "@/shared/api/http";

import { Skeleton } from "@/shared/ui/skeleton";

import { workspace } from "./styles";

export { workspace };

export function WorkspaceLoading({
  label,
  rows = 3,
}: {
  label: string;
  rows?: number;
}) {
  return (
    <View
      accessibilityLabel={label}
      accessibilityRole="progressbar"
      style={workspace.loading}
    >
      <Skeleton style={workspace.loadingHeading} />
      {Array.from({ length: rows }, (_, index) => (
        <Skeleton key={index} style={workspace.loadingRow} />
      ))}
    </View>
  );
}

export function WorkspaceError({
  error,
  onRetry,
}: {
  error: unknown;
  onRetry: () => void;
}) {
  return (
    <View style={workspace.state}>
      <Text accessibilityRole="alert" style={workspace.body}>
        {getErrorMessage(error)}
      </Text>
      <Pressable
        accessibilityRole="button"
        onPress={onRetry}
        style={({ pressed }) => [
          workspace.button,
          pressed && workspace.buttonPressed,
        ]}
      >
        <Text style={workspace.buttonText}>Повторить</Text>
      </Pressable>
    </View>
  );
}

export function getErrorMessage(error: unknown) {
  return error instanceof ApiError &&
    error.status < 500 &&
    error.message.length <= 280 &&
    !error.message.includes("<")
    ? error.message
    : "Не удалось выполнить запрос. Попробуйте ещё раз.";
}

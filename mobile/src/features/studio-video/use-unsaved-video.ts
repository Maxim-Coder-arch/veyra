import { useRouter } from "expo-router";
import { useEffect } from "react";
import { Alert, BackHandler } from "react-native";

export function useUnsavedVideo(dirty: boolean) {
  const router = useRouter();

  useEffect(() => {
    if (!dirty) return;

    const subscription = BackHandler.addEventListener(
      "hardwareBackPress",
      () => {
        Alert.alert("Выйти без сохранения изменений?", undefined, [
          { text: "Остаться", style: "cancel" },
          {
            text: "Выйти",
            style: "destructive",
            onPress: () => router.back(),
          },
        ]);

        return true;
      },
    );

    return () => subscription.remove();
  }, [dirty, router]);
}

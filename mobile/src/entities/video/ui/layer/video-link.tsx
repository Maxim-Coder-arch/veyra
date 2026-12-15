import { useRouter } from "expo-router";
import type { ReactNode } from "react";
import { Pressable, type StyleProp, type ViewStyle } from "react-native";

interface VideoLinkProps {
  href: string;
  accessibilityLabel?: string;
  style?: StyleProp<ViewStyle>;
  children: ReactNode | ((pressed: boolean) => ReactNode);
}

export function VideoLink({
  href,
  accessibilityLabel,
  style,
  children,
}: VideoLinkProps) {
  const router = useRouter();

  return (
    <Pressable
      accessibilityLabel={accessibilityLabel}
      accessibilityRole="link"
      onPress={() => router.push(href)}
      style={style}
    >
      {({ pressed }) =>
        typeof children === "function" ? children(pressed) : children
      }
    </Pressable>
  );
}

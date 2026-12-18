import { useQuery } from "@tanstack/react-query";

import { ScrollView, Text, View } from "react-native";

import { accountOptions } from "@/entities/user-settings";

import { useAccountActions } from "@/features/user-settings/use-account-actions";

import { useCurrentUser } from "@/shared/model/auth";

import { WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { AccountEmail } from "./account-email";

import { AccountPassword } from "./account-password";

import { AccountSessions, formatAccountDate } from "./account-sessions";

import { DeleteAccount } from "./delete-account";

import { styles } from "../styles/settings-page.styles";

export function AccountSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(accountOptions(userId));
  const actions = useAccountActions(userId);

  if (query.isPending) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceLoading label="Загрузка аккаунта" />
      </View>
    );
  }

  if (query.isError && !query.data) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceError
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      </View>
    );
  }

  const account = query.data;

  return (
    <ScrollView
      contentContainerStyle={styles.sectionContent}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <View style={workspace.stack}>
        {account && (
          <>
            <View style={workspace.panel}>
              <Text style={workspace.sectionTitle}>
                Информация об аккаунте
              </Text>
              <View style={styles.accountFacts}>
                <View style={styles.fact}>
                  <Text style={styles.factLabel}>Почта</Text>
                  <Text style={styles.factValue}>{account.email || "—"}</Text>
                </View>
                <View style={styles.fact}>
                  <Text style={styles.factLabel}>Подтверждение почты</Text>
                  <Text style={styles.factValue}>
                    {account.isEmailVerified
                      ? "Подтверждена"
                      : "Не подтверждена"}
                  </Text>
                </View>
                <View style={styles.fact}>
                  <Text style={styles.factLabel}>Дата регистрации</Text>
                  <Text style={styles.factValue}>
                    {formatAccountDate(account.createdAt)}
                  </Text>
                </View>
                <View style={styles.fact}>
                  <Text style={styles.factLabel}>Последний вход</Text>
                  <Text style={styles.factValue}>
                    {formatAccountDate(account.lastLoginAt)}
                  </Text>
                </View>
              </View>
            </View>

            <AccountEmail
              account={account}
              emailConfirm={actions.emailConfirm}
              emailRequest={actions.emailRequest}
            />
          </>
        )}

        <AccountPassword action={actions.password} />
        <AccountSessions action={actions.sessions} userId={userId} />
        <DeleteAccount action={actions.accountDelete} />
      </View>
    </ScrollView>
  );
}

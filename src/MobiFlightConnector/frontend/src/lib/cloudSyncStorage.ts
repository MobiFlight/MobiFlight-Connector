import Settings from "@/types/settings"
import { useSettingsStore } from "@/stores/settingsStore"
import messageExchange from "@/lib/messageExchange"
import { omit } from "lodash-es"

const STORAGE_KEYS = {
  LAST_SYNCED_HASH: "cloud_last_synced_hash",
  LAST_SYNCED_SETTINGS: "cloud_last_synced_settings",
  LAST_SYNCED_USER_ID: "cloud_last_synced_user_id",
  PENDING_HASH_RESET: "cloud_pending_hash_reset",
} as const

export const cloudSyncStorage = {
  getLastSyncedHash: (): string | null => {
    const settings = useSettingsStore.getState().settings
    if (!settings) return null

    if (localStorage.getItem(STORAGE_KEYS.PENDING_HASH_RESET)) {
      cloudSyncStorage.setLastSyncedHash("")
      return null
    }

    if (settings.CloudSettingsLastSyncedHash) {
      return settings.CloudSettingsLastSyncedHash
    }

    const legacyHash = localStorage.getItem(STORAGE_KEYS.LAST_SYNCED_HASH)
    if (!legacyHash) return null

    cloudSyncStorage.setLastSyncedHash(legacyHash)
    localStorage.removeItem(STORAGE_KEYS.LAST_SYNCED_HASH)
    return legacyHash
  },

  setLastSyncedHash: (hash: string): void => {
    const { settings, setSettings } = useSettingsStore.getState()
    if (!settings) {
      if (hash === "") {
        localStorage.setItem(STORAGE_KEYS.PENDING_HASH_RESET, "true")
      }
      return
    }

    localStorage.removeItem(STORAGE_KEYS.PENDING_HASH_RESET)
    if ((settings.CloudSettingsLastSyncedHash ?? "") === hash) {
      return
    }

    const updatedSettings: Settings = {
      ...settings,
      CloudSettingsLastSyncedHash: hash,
    }
    setSettings(updatedSettings)
    messageExchange.publish({
      key: "CommandUpdateSettings",
      payload: {
        Settings: omit(updatedSettings, "RecentFiles"),
      },
    })
  },

  getLastSyncedSettings: (): Settings | null => {
    const raw = localStorage.getItem(STORAGE_KEYS.LAST_SYNCED_SETTINGS)
    if (!raw) return null
    try {
      return JSON.parse(raw) as Settings
    } catch {
      return null
    }
  },

  setLastSyncedSettings: (settings: Settings): void => {
    localStorage.setItem(
      STORAGE_KEYS.LAST_SYNCED_SETTINGS,
      JSON.stringify(settings),
    )
  },

  getLastSyncedUserId: (): string | null => {
    return localStorage.getItem(STORAGE_KEYS.LAST_SYNCED_USER_ID)
  },

  setLastSyncedUserId: (userId: string): void => {
    localStorage.setItem(STORAGE_KEYS.LAST_SYNCED_USER_ID, userId)
  },

  clearSyncState: (): void => {
    cloudSyncStorage.setLastSyncedHash("")
    localStorage.removeItem(STORAGE_KEYS.LAST_SYNCED_HASH)
    localStorage.removeItem(STORAGE_KEYS.LAST_SYNCED_SETTINGS)
    localStorage.removeItem(STORAGE_KEYS.LAST_SYNCED_USER_ID)
  },

  clearSyncDataForNewUser: (newUserId: string): void => {
    cloudSyncStorage.setLastSyncedHash("")
    localStorage.removeItem(STORAGE_KEYS.LAST_SYNCED_HASH)
    localStorage.removeItem(STORAGE_KEYS.LAST_SYNCED_SETTINGS)
    localStorage.setItem(STORAGE_KEYS.LAST_SYNCED_USER_ID, newUserId)
  },
}

export default cloudSyncStorage

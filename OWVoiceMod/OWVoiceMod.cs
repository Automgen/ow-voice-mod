using HarmonyLib;
using OWML.Common;
using OWML.ModHelper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace OWVoiceMod;

public class OWVoiceMod : ModBehaviour
{
	private new static IModHelper ModHelper;
	private static readonly Dictionary<string, string> assetPaths = new();
	private static string creditsAssetPath;
	public static AudioSource audioSource;

	public static int randomDialogueNum = -1;

	private static bool conversations;
	private static bool hearthianRecordings;
	public static bool nomaiRecordings;
	private static bool paperNotes;
	public static bool nomaiScrolls;
	public static bool nomaiComputers;
	public static bool owlkWriting;
	private static float volume;
	// Maps display names (from selector) to language codes
	private static readonly Dictionary<string, string> languageNameToCode = new(StringComparer.OrdinalIgnoreCase)
	{
		{ "English",    "en"    },
		{ "Français",   "fr"    },
		{ "Español",    "es"    },
		{ "Deutsch",    "de"    },
		{ "Italiano",   "it"    },
		{ "Português",  "pt-BR" },
		{ "日本語",     "ja"    },
		{ "中文",       "zh-CN" }
	};

	// Maps game language enum strings to selector display names
	private static readonly Dictionary<string, string> gameLanguageToName = new(StringComparer.OrdinalIgnoreCase)
	{
		{ "english",            "English"   },
		{ "french",             "Français"  },
		{ "spanish",            "Español"   },
		{ "german",             "Deutsch"   },
		{ "italian",            "Italiano"  },
		{ "portuguese_brazil",  "Português" },
		{ "japanese",           "日本語"    },
		{ "chinese_simplified", "中文"      }
	};

	// Active language code (e.g. "en", "fr"). Default is "en".
	private static string language = "en";
	// Whether the user selected "Auto" (use game language) or a specific language
	private static bool languageIsAuto = true;

	private void Start()
	{
		ModHelper = base.ModHelper;

		RegisterAssets(Path.Combine(ModHelper.Manifest.ModFolderPath, "Assets"));

		// Detect game language and use it when selector is set to "Auto"
		try
		{
			var gameLanguage = TextTranslation.Get().GetLanguage().ToString().ToLower();
			if (gameLanguageToName.TryGetValue(gameLanguage, out var displayName)
			    && languageNameToCode.TryGetValue(displayName, out var code))
			{
				if (languageIsAuto)
				{
					language = code;
					ModHelper.Console.WriteLine($"Game language detected: {gameLanguage} → using voice language: {language}", MessageType.Info);
				}
			}
		}
		catch { /* Language detection failed, keep default */ }

		Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly());

		LoadManager.OnCompleteSceneLoad += OnCompleteSceneLoad;
	}

	private static string FormatAssetName(string assetName) => assetName.Replace(" ", "").Replace("_", "").ToLower();

	// Extract and validate language code from selector value (e.g. "Français" → "fr")
	private static string ExtractLanguageCode(string configValue)
	{
		if (string.IsNullOrWhiteSpace(configValue)) return "en";
		var trimmed = configValue.Trim();
		// Try display name first (selector returns display name like "Français")
		if (languageNameToCode.TryGetValue(trimmed, out var code)) return code;
		// Legacy: handle "en (English)" format
		if (trimmed.Contains("(")) trimmed = trimmed.Split('(')[0].Trim();
		return string.IsNullOrWhiteSpace(trimmed) ? "en" : trimmed;
	}

	public static void RegisterAssets(string assetsFolder)
	{
		try
		{
			foreach (var assetPath in Directory.EnumerateFiles(assetsFolder, "credits.xml", SearchOption.AllDirectories))
			{
				creditsAssetPath = assetPath;
				break;
			}

			foreach (var assetPath in Directory.EnumerateFiles(assetsFolder, "*.mp3", SearchOption.AllDirectories)
				.Concat(Directory.EnumerateFiles(assetsFolder, "*.wav", SearchOption.AllDirectories))
				.Concat(Directory.EnumerateFiles(assetsFolder, "*.ogg", SearchOption.AllDirectories)))
			{
				var assetName = Path.GetFileNameWithoutExtension(assetPath);
				assetPaths[FormatAssetName(assetName)] = assetPath;
			}
		}
		catch { ModHelper.Console.WriteLine("Error finding and registering assests!", MessageType.Error); }
	}

	public override object GetApi() => new OWVoiceModAPI();

	public override void Configure(IModConfig config)
	{
		// Load all settings with safe defaults if not found
		try { conversations = config.GetSettingsValue<bool>("conversations"); } catch { conversations = true; }
		try { hearthianRecordings = config.GetSettingsValue<bool>("hearthianRecordings"); } catch { hearthianRecordings = true; }
		try { nomaiRecordings = config.GetSettingsValue<bool>("nomaiRecordings"); } catch { nomaiRecordings = true; }
		try { paperNotes = config.GetSettingsValue<bool>("paperNotes"); } catch { paperNotes = true; }
		try { nomaiScrolls = config.GetSettingsValue<bool>("nomaiScrolls"); } catch { nomaiScrolls = true; }
		try { nomaiComputers = config.GetSettingsValue<bool>("nomaiComputers"); } catch { nomaiComputers = true; }
		try { owlkWriting = config.GetSettingsValue<bool>("owlkWriting"); } catch { owlkWriting = true; }
		try { volume = config.GetSettingsValue<float>("volume"); } catch { volume = 1.0f; }
		
		// Read language option — "Auto" uses game language, otherwise use selected value
		try
		{
			var cfgLang = config.GetSettingsValue<string>("language");
			if (string.IsNullOrWhiteSpace(cfgLang) || cfgLang.Equals("Auto", StringComparison.OrdinalIgnoreCase))
			{
				languageIsAuto = true;
				// language will be resolved from game language in Start()
			}
			else
			{
				languageIsAuto = false;
				var langCode = ExtractLanguageCode(cfgLang);
				if (!string.IsNullOrWhiteSpace(langCode)) language = langCode;
			}
		}
		catch { language = "en"; languageIsAuto = true; }
		
		if (audioSource != null) audioSource.volume = volume;
	}

	private static void OnCompleteSceneLoad(OWScene orignalScene, OWScene loadScene)
	{
		if (loadScene is OWScene.Credits_Fast or OWScene.Credits_Final)
		{
			var creditsAsset = FindObjectOfType<Credits>()._creditsAsset;
			try { creditsAsset.xml = new TextAsset(File.ReadAllText(creditsAssetPath)); }
			catch { ModHelper.Console.WriteLine("Credits file not found!", MessageType.Error); }
		}
		else if (loadScene is OWScene.SolarSystem or OWScene.EyeOfTheUniverse)
		{
			// Gives time for Start to run
			ModHelper.Events.Unity.FireOnNextUpdate(() =>
			{
				audioSource = Locator.GetPlayerBody().gameObject.AddComponent<AudioSource>();
				audioSource.volume = volume;
				audioSource.outputAudioMixerGroup = Locator.GetAudioMixer().GetAudioMixerGroup(OWAudioMixer.TrackName.Player);
				// Scales based on master volume

				var characterDialogueTrees = Resources.FindObjectsOfTypeAll<CharacterDialogueTree>();
				foreach (var characterDialogueTree in characterDialogueTrees)
				{
					characterDialogueTree.OnAdvancePage += (nodeName, pageNum) => OnAdvancePage(characterDialogueTree, nodeName, pageNum);
					characterDialogueTree.OnEndConversation += OnEndConversation;
				}
			});
		}
	}

	private static void OnAdvancePage(CharacterDialogueTree characterDialogueTree, string nodeName, int pageNum)
	{
		var xmlCharacterDialogueAsset = characterDialogueTree._xmlCharacterDialogueAsset;
		var characterName = characterDialogueTree._characterName;

		if (!conversations && characterName is not (CharacterDialogueTree.RECORDING_NAME or CharacterDialogueTree.SIGN_NAME)) return;
		if (!hearthianRecordings && characterName is CharacterDialogueTree.RECORDING_NAME) return;
		if (!paperNotes && characterName is CharacterDialogueTree.SIGN_NAME) return;

		UnloadAudio();

		var currentAssetName = $"{xmlCharacterDialogueAsset.name} {nodeName} {(randomDialogueNum != -1 ? randomDialogueNum : pageNum)}";

		LoadAudio(currentAssetName);
	}

	private static void OnEndConversation() => UnloadAudio();

	public static async void LoadAudio(string assetName)
	{
		if (assetPaths.TryGetValue(FormatAssetName(assetName), out var assetPath))
		{
			ModHelper.Console.WriteLine($"Found audio for {assetName}", MessageType.Success);
			audioSource.clip = await GetAudio(assetPath);
			if (volume > 0 && audioSource.clip != null) audioSource.Play();
		}
		else
		{
			ModHelper.Console.WriteLine($"Couldn't find audio for {assetName}", MessageType.Error);
		}
	}

	public static void UnloadAudio()
	{
		if (audioSource.clip == null) return;
		audioSource.Stop();
		Destroy(audioSource.clip);
		audioSource.loop = false;
	}

	private static async Task<AudioClip> GetAudio(string path)
	{
		var audioType = Path.GetExtension(path) switch
		{
			".ogg" => UnityEngine.AudioType.OGGVORBIS,
			".wav" => UnityEngine.AudioType.WAV,
			".mp3" => UnityEngine.AudioType.MPEG,
			_ => throw new ArgumentOutOfRangeException()
		};

		path = $"file:///{path.Replace("+", "%2B")}";
		using var uwr = UnityWebRequestMultimedia.GetAudioClip(path, audioType);

		uwr.SendWebRequest();
		while (!uwr.isDone) await Task.Yield();

		if (uwr.isNetworkError || uwr.isHttpError)
		{
			ModHelper.Console.WriteLine(uwr.error, MessageType.Error);
			return null;
		}

		return DownloadHandlerAudioClip.GetContent(uwr);
	}
}

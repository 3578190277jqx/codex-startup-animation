namespace CodexStartup {
 internal sealed class StartupInputGate {
  bool previousLeft,previousEscape;
  public StartupInputGate(bool left,bool escape){previousLeft=left;previousEscape=escape;}
  public bool ShouldSkip(bool active,bool left,bool escape){bool pressed=(left&&!previousLeft)||(escape&&!previousEscape);previousLeft=left;previousEscape=escape;return active&&pressed;}
 }
}

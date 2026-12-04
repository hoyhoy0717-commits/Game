#==============================================================================
# ■ [몬스터 시스템 06] 맵 연동
#------------------------------------------------------------------------------
#  · 풀숲(지형 태그) 야생 조우
#  · Mon.xxx 로 예약된 화면 호출 처리
#  · 이벤트 실행 중 전투가 끝날 때까지 다음 명령을 멈춤
#    (그래서 전투 직후 "조건 분기: 변수 [결과] == 1" 로 승패 분기 가능)
#  · 단축키로 파티 / 도감 열기
#==============================================================================

class Interpreter
  alias mon_execute_command execute_command
  def execute_command
    return false if $game_temp.mon_call != nil
    return mon_execute_command
  end
end

class Game_Player < Game_Character
  alias mon_increase_steps increase_steps
  def increase_steps
    mon_increase_steps
    mon_check_encounter
  end

  def mon_check_encounter
    return if $game_temp.mon_call != nil or @move_route_forcing
    return if $game_system.map_interpreter.running?
    return if $DEBUG and Input.press?(Input::CTRL)   # 테스트 플레이: Ctrl 누르면 조우 없음
    return if $game_party.first_able_monster == nil
    table = MonConfig::ENCOUNTERS[$game_map.map_id]
    return if table == nil or table.empty?
    return unless terrain_tag == MonConfig::GRASS_TERRAIN_TAG
    return unless rand(MonConfig::ENCOUNTER_RATE) == 0
    total = 0
    for e in table
      total += e[3]
    end
    r = rand(total)
    for sp, min, max, w in table
      if r < w
        Mon.wild(sp, min + rand(max - min + 1))
        return
      end
      r -= w
    end
  end
end

class Scene_Map
  alias mon_update update
  def update
    mon_update
    return if $scene != self
    return if $game_player.moving? or $game_temp.message_window_showing
    if $game_temp.mon_call != nil
      call = $game_temp.mon_call
      $game_temp.mon_call = nil
      mon_open(call)
      return
    end
    return if $game_system.map_interpreter.running?
    if Input.trigger?(MonConfig::PARTY_KEY)
      $game_system.se_play($data_system.decision_se)
      mon_open([:party])
    elsif Input.trigger?(MonConfig::DEX_KEY)
      $game_system.se_play($data_system.decision_se)
      mon_open([:dex])
    end
  end

  def mon_open(call)
    $game_player.straighten
    case call[0]
    when :battle
      $game_temp.map_bgm = $game_system.playing_bgm
      $game_system.bgm_stop
      $game_system.se_play($data_system.battle_start_se)
      $game_system.bgm_play($game_system.battle_bgm)
      $scene = Scene_MonBattle.new(call[1])
    when :party   then $scene = Scene_MonParty.new
    when :pc      then $scene = Scene_MonPC.new
    when :starter then $scene = Scene_MonStarter.new
    when :dex     then $scene = Scene_MonDex.new
    end
  end
end

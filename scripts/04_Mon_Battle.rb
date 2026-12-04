#==============================================================================
# ■ [몬스터 시스템 04] 전투 화면 (Scene_MonBattle)
#------------------------------------------------------------------------------
#  1:1 턴제 전투. 싸운다 / 가방 / 몬스터 / 도망
#  타입 상성, 자속 보정(1.5배), 급소, 능력 랭크, 포획, 경험치, 레벨업,
#  기술 습득, 진화, 트레이너 연전, 상금, 전멸 처리를 지원합니다.
#==============================================================================

#==============================================================================
# ■ Window_MonStatus : 이름 / 레벨 / HP 바 (적·아군)
#==============================================================================
class Window_MonStatus < Window_Base
  attr_reader :display_hp

  def initialize(x, y, is_player)
    @is_player = is_player
    super(x, y, 300, is_player ? 112 : 80)
    self.contents = Bitmap.new(width - 32, height - 32)
    self.back_opacity = 200
    @mon = nil
  end

  def set(mon)
    @mon = mon
    @display_hp = mon.hp
    refresh
  end

  def refresh
    self.contents.clear
    return if @mon == nil
    m = @mon
    self.contents.font.color = normal_color
    self.contents.draw_text(0, -4, 180, 32, m.name)
    self.contents.draw_text(180, -4, 88, 32, "Lv" + m.level.to_s, 2)
    if !@is_player and $game_party.mon_caught.include?(m.species)
      self.contents.blt(150, 2, MonGraphics.ball_bitmap, Rect.new(0, 0, 24, 24), 160)
    end
    draw_mon_hp_bar(m, 0, 30, 268, @display_hp)
    if @is_player
      self.contents.draw_text(0, 36, 268, 32, "#{@display_hp} / #{m.maxhp}", 2)
      cur  = MonData.exp_for(m.level)
      nxt  = m.next_exp
      rate = (m.level >= MonConfig::MAX_LEVEL ? 0 : (m.exp - cur).to_f / [nxt - cur, 1].max)
      draw_mon_bar(28, 70, 240, 6, rate, Color.new(80, 168, 248))
      self.contents.font.size = 14
      self.contents.font.color = system_color
      self.contents.draw_text(0, 62, 28, 18, "EXP")
      self.contents.font.size = Font.default_size
    end
  end

  def hp_moving?
    return (@mon != nil and @display_hp != @mon.hp)
  end

  def update
    super
    return unless hp_moving?
    step = [@mon.maxhp / 48, 1].max
    if @display_hp > @mon.hp
      @display_hp = [@display_hp - step, @mon.hp].max
    else
      @display_hp = [@display_hp + step, @mon.hp].min
    end
    refresh
  end
end

#==============================================================================
# ■ Window_MonMoves : 기술 선택 (2x2)
#==============================================================================
class Window_MonMoves < Window_Selectable
  def initialize
    super(0, 352, 440, 128)
    @column_max = 2
    self.contents = Bitmap.new(width - 32, height - 32)
    self.index = 0
  end

  def set(mon)
    @mon = mon
    @item_max = mon.moves.size
    self.index = [self.index, @item_max - 1].min
    refresh
  end

  def move; return @mon.moves[self.index]; end

  def refresh
    self.contents.clear
    cw = width / @column_max - 32
    for i in 0...@item_max
      mv = @mon.moves[i]
      x = i % 2 * (cw + 32)
      y = i / 2 * 32
      self.contents.fill_rect(x + 2, y + 8, 6, 18, MonGraphics.type_color(mv.type))
      self.contents.font.color = (mv.pp > 0 ? normal_color : disabled_color)
      self.contents.draw_text(x + 14, y, cw - 14, 32, mv.name)
    end
  end
end

class Window_MonMoveInfo < Window_Base
  def initialize
    super(440, 352, 200, 128)
    self.contents = Bitmap.new(width - 32, height - 32)
  end

  def set(move)
    return if @move == move and @pp == move.pp
    @move = move
    @pp = move.pp
    self.contents.clear
    self.contents.font.color = system_color
    self.contents.draw_text(0, 0, 60, 32, "PP")
    self.contents.draw_text(0, 32, 60, 32, "타입")
    self.contents.draw_text(0, 64, 60, 32, "위력")
    self.contents.font.color = (move.pp > 0 ? normal_color : knockout_color)
    self.contents.draw_text(60, 0, 108, 32, "#{move.pp}/#{move.max_pp}", 2)
    self.contents.font.color = normal_color
    self.contents.draw_text(60, 32, 108, 32, MonData.type_name(move.type), 2)
    self.contents.draw_text(60, 64, 108, 32, (move.power > 0 ? move.power.to_s : "-"), 2)
  end
end

#==============================================================================
# ■ Window_MonBag : 전투 중 가방 (포획구·회복약)
#==============================================================================
class Window_MonBag < Window_Selectable
  def initialize
    super(160, 64, 320, 256)
    self.index = 0
    refresh
  end

  def item_id; return @data[self.index]; end
  def empty?;  return @data.empty?;      end

  def refresh
    @data = []
    for id in MonConfig::BALL_ITEMS.keys.sort + MonConfig::HEAL_ITEMS.keys.sort
      next if $data_items[id] == nil
      @data.push(id) if $game_party.item_number(id) > 0
    end
    @item_max = @data.size
    self.contents.dispose if self.contents != nil
    self.contents = Bitmap.new(width - 32, [@item_max, 1].max * 32)
    for i in 0...@item_max
      item = $data_items[@data[i]]
      self.contents.font.color = normal_color
      self.contents.draw_text(4, i * 32, 200, 32, item.name)
      self.contents.draw_text(200, i * 32, 84, 32, "x" + $game_party.item_number(@data[i]).to_s, 2)
    end
  end
end

#==============================================================================
# ■ Scene_MonBattle
#==============================================================================
class Scene_MonBattle
  ENEMY_POS = [480, 196]   # 스프라이트 발 위치
  ACTOR_POS = [170, 350]

  def initialize(opt)
    @enemies    = opt[:enemies]
    @wild       = opt[:wild]
    @trainer    = opt[:trainer]
    @money      = (opt[:money] || 0)
    @can_lose   = (opt.key?(:can_lose) ? opt[:can_lose] : false)
    @can_escape = (opt.key?(:can_escape) ? opt[:can_escape] : @wild)
  end

  #--------------------------------------------------------------------------
  # 메인
  #--------------------------------------------------------------------------
  def main
    @enemy = @enemies[0]
    @actor = $game_party.first_able_monster
    @participants = [@actor]
    @leveled = []
    @actor_stage = [0, 0]
    @enemy_stage = [0, 0]
    @escape_tries = 0
    @result = nil
    $game_party.mon_see(@enemy.species)
    create_all
    Graphics.transition(20)
    battle_intro
    until @result
      turn
    end
    evolution_phase if @result != :lose
    Graphics.freeze
    dispose_all
    finish
  end

  def create_all
    @viewport = Viewport.new(0, 0, 640, 480)
    @back = Sprite.new(@viewport)
    name = $game_map.battleback_name
    if name != nil and name != ""
      @back.bitmap = RPG::Cache.battleback(name)
      @own_back = false
    else
      @back.bitmap = Bitmap.new(640, 480)
      b = @back.bitmap
      MonGraphics.vgradient(b, 0, 0, 640, 240, Color.new(120, 176, 232), Color.new(200, 232, 248))
      MonGraphics.vgradient(b, 0, 240, 640, 240, Color.new(136, 192, 104), Color.new(88, 144, 72))
      MonGraphics.fill_ellipse(b, ENEMY_POS[0], ENEMY_POS[1] - 6, 120, 28, Color.new(72, 128, 64))
      MonGraphics.fill_ellipse(b, ACTOR_POS[0], ACTOR_POS[1] - 6, 140, 32, Color.new(72, 128, 64))
      @own_back = true
    end
    @enemy_sprite = Sprite.new(@viewport)
    @enemy_sprite.z = 10
    @actor_sprite = Sprite.new(@viewport)
    @actor_sprite.z = 20
    @actor_sprite.mirror = true
    @ball_sprite = Sprite.new(@viewport)
    @ball_sprite.bitmap = MonGraphics.ball_bitmap
    @ball_sprite.ox = 12
    @ball_sprite.oy = 12
    @ball_sprite.z = 30
    @ball_sprite.visible = false
    set_sprite(@enemy_sprite, @enemy, ENEMY_POS)
    @actor_sprite.visible = false
    @enemy_window = Window_MonStatus.new(16, 16, false)
    @enemy_window.set(@enemy)
    @actor_window = Window_MonStatus.new(324, 232, true)
    @actor_window.visible = false
    @message = Window_MonHelp.new(0, 352, 640, 128)
    @message.z = 100
    @command = Window_Command.new(200, ["싸운다", "가방", "몬스터", "도망친다"])
    @command.x = 440
    @command.y = 320
    @command.z = 110
    @command.visible = false
    @command.active = false
    @moves = Window_MonMoves.new
    @moves.z = 110
    @moves.visible = false
    @moves.active = false
    @move_info = Window_MonMoveInfo.new
    @move_info.z = 110
    @move_info.visible = false
    @windows = [@enemy_window, @actor_window, @message, @command, @moves, @move_info]
  end

  def dispose_all
    for w in @windows
      w.dispose
    end
    @back.bitmap.dispose if @own_back
    for s in [@back, @enemy_sprite, @actor_sprite, @ball_sprite]
      s.dispose
    end
    @viewport.dispose
  end

  def set_sprite(sprite, mon, pos)
    sprite.bitmap = MonGraphics.bitmap(mon.species)
    sprite.ox = sprite.bitmap.width / 2
    sprite.oy = sprite.bitmap.height
    sprite.x = pos[0]
    sprite.y = pos[1]
    sprite.zoom_x = sprite.zoom_y = 1.0
    sprite.opacity = 255
    sprite.visible = true
  end

  #--------------------------------------------------------------------------
  # 공용 대기 루프
  #--------------------------------------------------------------------------
  def update_basic
    Graphics.update
    Input.update
    for w in @windows
      w.update if w.visible
    end
    @enemy_sprite.update
    @actor_sprite.update
  end

  def wait(frames)
    frames.times { update_basic }
  end

  def wait_hp
    update_basic while @enemy_window.hp_moving? or @actor_window.hp_moving?
  end

  # 메시지 출력 후 결정키 대기
  def msg(text, need_input = true)
    @message.set_text(text)
    wait(8)
    return unless need_input
    loop do
      update_basic
      break if Input.trigger?(Input::C) or Input.trigger?(Input::B)
    end
  end

  def label(mon)
    return mon.name if mon == @actor
    return "야생 " + mon.name if @wild
    return "상대 " + mon.name
  end

  def j(word, a, b); return MonData.josa(word, a, b); end

  #--------------------------------------------------------------------------
  # 연출
  #--------------------------------------------------------------------------
  def anim_send_out(sprite, mon, pos)
    set_sprite(sprite, mon, pos)
    for i in 1..12
      sprite.zoom_x = sprite.zoom_y = i / 12.0
      sprite.opacity = i * 21
      update_basic
    end
    sprite.zoom_x = sprite.zoom_y = 1.0
  end

  def anim_withdraw(sprite)
    for i in 1..10
      sprite.zoom_x = sprite.zoom_y = 1.0 - i / 10.0
      update_basic
    end
    sprite.visible = false
  end

  def anim_hit(sprite)
    MonConfig.play_se(MonConfig::HIT_SE)
    for i in 0...4
      sprite.visible = (i % 2 == 1)
      wait(4)
    end
    sprite.visible = true
  end

  def anim_attack(sprite, dir)
    for i in [6, 6, -6, -6]
      sprite.x += i * dir
      update_basic
    end
  end

  def anim_faint(sprite)
    for i in 1..16
      sprite.y += 4
      sprite.opacity -= 16
      update_basic
    end
    sprite.visible = false
  end

  #--------------------------------------------------------------------------
  # 시작
  #--------------------------------------------------------------------------
  def battle_intro
    if @wild
      msg("앗! 야생 " + j(@enemy.name, "이", "가") + " 튀어나왔다!")
    else
      msg(j(@trainer, "이", "가") + " 승부를 걸어왔다!")
      msg(j(@trainer, "은", "는") + " " + j(@enemy.name, "을", "를") + " 내보냈다!")
    end
    send_out_actor(@actor)
  end

  def send_out_actor(mon)
    @actor = mon
    @actor_stage = [0, 0]
    @participants.push(mon) unless @participants.include?(mon)
    @message.set_text("가랏! " + mon.name + "!")
    anim_send_out(@actor_sprite, mon, ACTOR_POS)
    @actor_window.set(mon)
    @actor_window.visible = true
    wait(20)
  end

  #--------------------------------------------------------------------------
  # 한 턴
  #--------------------------------------------------------------------------
  def turn
    action = player_command
    enemy_move = choose_enemy_move
    case action[0]
    when :run
      if try_escape
        $game_system.se_play($data_system.escape_se)
        msg("무사히 도망쳤다!")
        @result = :escape
        return
      end
      msg("도망칠 수 없었다!")
      enemy_turn(enemy_move)
    when :ball
      throw_ball(action[1])
      enemy_turn(enemy_move) unless @result
    when :heal
      use_heal(action[1], action[2])
      enemy_turn(enemy_move)
    when :switch
      msg("돌아와, " + @actor.name + "!", false)
      anim_withdraw(@actor_sprite)
      send_out_actor(action[1])
      enemy_turn(enemy_move)
    when :move
      act_first = actor_goes_first?(action[1], enemy_move)
      order = act_first ? [[@actor, @enemy, action[1]], [@enemy, @actor, enemy_move]] :
                          [[@enemy, @actor, enemy_move], [@actor, @enemy, action[1]]]
      for user, target, move in order
        next if user.fainted? or @result
        break if user != @actor and user != @enemy  # 교체됨
        execute_move(user, target, move)
        check_faint
      end
    end
  end

  def enemy_turn(move)
    return if @result or @enemy.fainted?
    execute_move(@enemy, @actor, move)
    check_faint
  end

  def actor_goes_first?(amove, emove)
    ap = (amove.effect == :priority ? 1 : 0)
    ep = (emove.effect == :priority ? 1 : 0)
    return ap > ep if ap != ep
    return @actor.speed > @enemy.speed if @actor.speed != @enemy.speed
    return rand(2) == 0
  end

  #--------------------------------------------------------------------------
  # 명령 입력
  #--------------------------------------------------------------------------
  def player_command
    loop do
      # 모든 기술 PP 가 0 이면 발버둥만 가능
      @message.set_text(j(@actor.name, "은", "는") + " 무엇을 할까?")
      @command.visible = true
      @command.active = true
      @command.index = 0 if @command.index < 0
      choice = nil
      loop do
        update_basic
        if Input.trigger?(Input::C)
          $game_system.se_play($data_system.decision_se)
          choice = @command.index
          break
        end
      end
      @command.active = false
      @command.visible = false
      case choice
      when 0
        if @actor.usable_moves.empty?
          msg(j(@actor.name, "은", "는") + " 쓸 수 있는 기술이 없다!")
          return [:move, Game_MonMove.new(:STRUGGLE)]
        end
        mv = choose_move
        return [:move, mv] if mv
      when 1
        r = choose_bag
        return r if r
      when 2
        target = choose_party(false)
        if target
          if target == @actor
            msg(j(target.name, "은", "는") + " 이미 싸우고 있다!")
          elsif target.fainted?
            msg(j(target.name, "은", "는") + " 싸울 수 없다!")
          else
            return [:switch, target]
          end
        end
      when 3
        unless @can_escape
          msg(@wild ? "도망칠 수 없다!" : "트레이너와의 승부에서 등을 보일 수는 없다!")
          next
        end
        return [:run]
      end
    end
  end

  def choose_move
    @moves.set(@actor)
    @moves.visible = @moves.active = true
    @move_info.visible = true
    result = nil
    loop do
      update_basic
      @move_info.set(@moves.move)
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        break
      end
      if Input.trigger?(Input::C)
        if @moves.move.pp <= 0
          $game_system.se_play($data_system.buzzer_se)
          next
        end
        $game_system.se_play($data_system.decision_se)
        result = @moves.move
        break
      end
    end
    @moves.visible = @moves.active = false
    @move_info.visible = false
    return result
  end

  def choose_bag
    bag = Window_MonBag.new
    bag.z = 200
    if bag.empty?
      bag.dispose
      msg("사용할 수 있는 도구가 없다!")
      return nil
    end
    @message.set_text("어떤 도구를 사용할까?")
    result = nil
    bag.active = true
    loop do
      Graphics.update
      Input.update
      bag.update
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        break
      end
      if Input.trigger?(Input::C)
        id = bag.item_id
        $game_system.se_play($data_system.decision_se)
        if MonConfig::BALL_ITEMS.key?(id)
          result = [:ball, id]
          break
        end
        bag.visible = false
        target = choose_party(false)
        bag.visible = true
        next if target == nil
        if target.fainted? or target.hp >= target.maxhp
          msg("사용해도 효과가 없다.")
          @message.set_text("어떤 도구를 사용할까?")
          next
        end
        result = [:heal, id, target]
        break
      end
    end
    bag.dispose
    return result
  end

  # forced = true 면 취소 불가 (쓰러졌을 때 교체)
  def choose_party(forced)
    win = Window_MonParty.new(160, 32)
    win.z = 200
    win.active = true
    info = Window_MonHelp.new(160, 32 + win.height, 320)
    info.z = 200
    info.set_text(forced ? "다음 몬스터를 고르세요" : "누구를 선택할까?")
    result = nil
    loop do
      Graphics.update
      Input.update
      win.update
      if Input.trigger?(Input::B) and !forced
        $game_system.se_play($data_system.cancel_se)
        break
      end
      if Input.trigger?(Input::C)
        m = win.mon
        if forced and (m.fainted? or m == @actor)
          $game_system.se_play($data_system.buzzer_se)
          next
        end
        $game_system.se_play($data_system.decision_se)
        result = m
        break
      end
    end
    win.dispose
    info.dispose
    return result
  end

  #--------------------------------------------------------------------------
  # 적 AI
  #--------------------------------------------------------------------------
  def choose_enemy_move
    usable = @enemy.usable_moves
    return Game_MonMove.new(:STRUGGLE) if usable.empty?
    if !@wild and rand(100) < 60
      best = usable[0]
      best_score = -1.0
      for mv in usable
        score = mv.power * MonData.effectiveness(mv.type, @actor.types)
        score *= 1.5 if @enemy.types.include?(mv.type)
        score = 20 if mv.power == 0
        if score > best_score
          best = mv
          best_score = score
        end
      end
      return best
    end
    return usable[rand(usable.size)]
  end

  #--------------------------------------------------------------------------
  # 기술 실행
  #--------------------------------------------------------------------------
  def stage_of(mon); return (mon == @actor ? @actor_stage : @enemy_stage); end

  def stage_mult(n)
    return (2 + n) / 2.0 if n >= 0
    return 2.0 / (2 - n)
  end

  def execute_move(user, target, move)
    move.pp -= 1 if move.id != :STRUGGLE and move.pp > 0
    msg(label(user) + "의 " + move.name + "!", false)
    anim_attack(user == @actor ? @actor_sprite : @enemy_sprite, user == @actor ? 1 : -1)
    wait(10)
    if rand(100) >= move.acc
      msg("그러나 " + label(user) + "의 공격은 빗나갔다!")
      return
    end
    if move.power > 0
      deal_damage(user, target, move)
    else
      apply_effect(user, target, move)
    end
  end

  def deal_damage(user, target, move)
    eff = MonData.effectiveness(move.type, target.types)
    if eff == 0
      msg(label(target) + "에게는 효과가 없는 것 같다...")
      return
    end
    atk = user.attack * stage_mult(stage_of(user)[0])
    dfn = target.defense * stage_mult(stage_of(target)[1])
    base = ((2.0 * user.level / 5 + 2) * move.power * atk / dfn) / 50 + 2
    base *= 1.5 if user.types.include?(move.type)
    crit = (rand(16) == 0)
    base *= 1.5 if crit
    base *= eff
    base *= (85 + rand(16)) / 100.0
    dmg = [base.to_i, 1].max
    dmg = [dmg, target.hp].min
    anim_hit(target == @actor ? @actor_sprite : @enemy_sprite)
    target.hp -= dmg
    wait_hp
    msg("급소에 맞았다!") if crit
    msg("효과가 굉장했다!") if eff > 1
    msg("효과가 별로인 듯하다...") if eff < 1
  end

  def apply_effect(user, target, move)
    case move.effect
    when :atk_down then change_stage(target, 0, -1)
    when :def_down then change_stage(target, 1, -1)
    when :atk_up   then change_stage(user, 0, 1)
    when :def_up   then change_stage(user, 1, 1)
    else msg("하지만 아무 일도 일어나지 않았다!")
    end
  end

  def change_stage(mon, i, n)
    st = stage_of(mon)
    stat = ["공격", "방어"][i]
    if (n > 0 and st[i] >= 6) or (n < 0 and st[i] <= -6)
      msg(label(mon) + "의 " + j(stat, "은", "는") + " 더 이상 " + (n > 0 ? "오르지" : "떨어지지") + " 않는다!")
      return
    end
    st[i] += n
    msg(label(mon) + "의 " + j(stat, "이", "가") + " " + (n > 0 ? "올랐다!" : "떨어졌다!"))
  end

  #--------------------------------------------------------------------------
  # 쓰러짐 처리
  #--------------------------------------------------------------------------
  def check_faint
    if @enemy.fainted? and @enemy_sprite.visible
      anim_faint(@enemy_sprite)
      msg(label(@enemy) + "은(는) 쓰러졌다!")
      give_exp_all
      next_enemy
    end
    return if @result
    if @actor.fainted? and @actor_sprite.visible
      anim_faint(@actor_sprite)
      msg(j(@actor.name, "은", "는") + " 쓰러졌다!")
      if $game_party.first_able_monster == nil
        lose
      else
        mon = choose_party(true)
        send_out_actor(mon)
      end
    end
  end

  def next_enemy
    idx = @enemies.index(@enemy) + 1
    if idx >= @enemies.size
      win
      return
    end
    @enemy = @enemies[idx]
    @enemy_stage = [0, 0]
    @participants = [@actor]
    $game_party.mon_see(@enemy.species)
    msg(j(@trainer, "은", "는") + " " + j(@enemy.name, "을", "를") + " 내보냈다!", false)
    anim_send_out(@enemy_sprite, @enemy, ENEMY_POS)
    @enemy_window.set(@enemy)
    wait(20)
  end

  def win
    @result = :win
    return if @wild
    $game_system.me_play($game_system.battle_end_me)
    msg(j(@trainer, "와", "과") + "의 승부에서 이겼다!")
    if @money > 0
      $game_party.gain_gold(@money)
      msg("상금으로 " + @money.to_s + " " + $data_system.words.gold + "을(를) 받았다!")
    end
  end

  def lose
    @result = :lose
    if @can_lose
      msg("승부에서 졌다...")
    else
      msg("싸울 수 있는 몬스터가 없다...")
      msg("눈앞이 캄캄해졌다!")
    end
  end

  #--------------------------------------------------------------------------
  # 경험치 / 레벨업 / 기술 습득
  #--------------------------------------------------------------------------
  def give_exp_all
    alive = @participants.select { |m| !m.fainted? and $game_party.monsters.include?(m) }
    return if alive.empty?
    total = @enemy.data[:exp] * @enemy.level / 7
    total = total * 3 / 2 unless @wild
    share = [total / alive.size, 1].max
    for mon in alive
      give_exp(mon, share)
    end
  end

  def give_exp(mon, amount)
    return if mon.level >= MonConfig::MAX_LEVEL
    mon.exp += amount
    msg(j(mon.name, "은", "는") + " 경험치 " + amount.to_s + "을(를) 얻었다!")
    @actor_window.refresh if mon == @actor
    while mon.can_level_up?
      mon.level_up!
      if mon == @actor
        @actor_window.set(mon)
      end
      MonConfig.play_me(MonConfig::LEVELUP_ME)
      msg(j(mon.name, "은", "는") + " 레벨 " + j(mon.level.to_s, "으로", "로") + " 올랐다!")
      @leveled.push(mon) unless @leveled.include?(mon)
      for mid in mon.moves_at(mon.level)
        try_learn(mon, mid)
      end
    end
  end

  def try_learn(mon, mid)
    return if mon.has_move?(mid)
    mname = MonData.move(mid)[:name]
    if mon.learn_move(mid)
      msg(j(mon.name, "은", "는") + " 새로 " + j(mname, "을", "를") + " 배웠다!")
      return
    end
    msg(j(mon.name, "은", "는") + " " + j(mname, "을", "를") + " 배우고 싶어 한다...")
    msg("하지만 기술을 4개까지만 기억할 수 있다! 어떤 기술을 잊게 할까?")
    names = []
    for m in mon.moves
      names.push(m.name)
    end
    names.push(mname + " 포기")
    win = Window_Command.new(240, names)
    win.x = 200
    win.y = 80
    win.z = 200
    idx = nil
    loop do
      Graphics.update
      Input.update
      win.update
      if Input.trigger?(Input::C)
        $game_system.se_play($data_system.decision_se)
        idx = win.index
        break
      end
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        idx = names.size - 1
        break
      end
    end
    win.dispose
    if idx == names.size - 1
      msg(j(mon.name, "은", "는") + " 결국 " + j(mname, "을", "를") + " 배우지 않았다.")
      return
    end
    old = mon.moves[idx].name
    mon.replace_move(idx, mid)
    msg("1, 2, 3... 짠! " + j(mon.name, "은", "는") + " " + j(old, "을", "를") + " 깨끗이 잊었다!")
    msg("그리고 " + j(mname, "을", "를") + " 배웠다!")
  end

  #--------------------------------------------------------------------------
  # 포획
  #--------------------------------------------------------------------------
  def throw_ball(item_id)
    item = $data_items[item_id]
    unless @wild
      msg("트레이너의 몬스터에게는 던질 수 없다!")
      return
    end
    $game_party.lose_item(item_id, 1)
    msg(j(item.name, "을", "를") + " 던졌다!", false)
    # 던지기 연출
    sx, sy = ACTOR_POS[0], ACTOR_POS[1] - 80
    ex, ey = ENEMY_POS[0], ENEMY_POS[1] - 60
    @ball_sprite.visible = true
    for i in 0..20
      r = i / 20.0
      @ball_sprite.x = sx + (ex - sx) * r
      @ball_sprite.y = sy + (ey - sy) * r - Math.sin(r * Math::PI) * 80
      @ball_sprite.angle = i * 36
      update_basic
    end
    @ball_sprite.angle = 0
    @enemy_sprite.color = Color.new(255, 255, 255, 200)
    anim_withdraw(@enemy_sprite)
    @enemy_sprite.color = Color.new(0, 0, 0, 0)
    for i in 0..10
      @ball_sprite.y = ey + (ENEMY_POS[1] - 12 - ey) * i / 10
      update_basic
    end
    # 판정
    bonus = MonConfig::BALL_ITEMS[item_id]
    rate = MonData.species(@enemy.species)[:catch]
    a = ((3.0 * @enemy.maxhp - 2.0 * @enemy.hp) * rate * bonus / (3.0 * @enemy.maxhp)).to_i
    caught = (a >= 255 or rand(255) < a)
    shakes = (caught ? 3 : rand(3))
    for s in 0...shakes
      wait(20)
      for d in [-20, 20, 0]
        @ball_sprite.angle = d
        wait(5)
      end
    end
    wait(20)
    if caught
      MonConfig.play_me(MonConfig::CATCH_ME)
      msg("신난다! 야생 " + j(@enemy.name, "을", "를") + " 잡았다!")
      if $game_party.add_monster(@enemy) == :box
        msg(j(@enemy.name, "은", "는") + " 박스로 전송되었다!")
      end
      @result = :catch
      return
    end
    @ball_sprite.visible = false
    anim_send_out(@enemy_sprite, @enemy, ENEMY_POS)
    text = ["아아! 몬스터가 나와 버렸다!", "아깝다! 거의 잡았는데!", "아아! 조금만 더하면 잡을 수 있었는데!"]
    msg(text[shakes])
  end

  #--------------------------------------------------------------------------
  # 회복약
  #--------------------------------------------------------------------------
  def use_heal(item_id, target)
    item = $data_items[item_id]
    $game_party.lose_item(item_id, 1)
    $game_system.se_play($data_system.decision_se)
    healed = target.heal_hp(MonConfig::HEAL_ITEMS[item_id])
    wait_hp
    msg(j(item.name, "을", "를") + " 사용했다! " + target.name + "의 HP가 " + healed.to_s + " 회복되었다!")
  end

  #--------------------------------------------------------------------------
  # 도망
  #--------------------------------------------------------------------------
  def try_escape
    @escape_tries += 1
    return true if @actor.speed >= @enemy.speed
    chance = @actor.speed * 128 / [@enemy.speed, 1].max + 30 * @escape_tries
    return rand(256) < chance
  end

  #--------------------------------------------------------------------------
  # 진화 (전투 종료 후)
  #--------------------------------------------------------------------------
  def evolution_phase
    for mon in @leveled
      target = mon.evolution_target
      next if target == nil or mon.fainted?
      for w in @windows
        w.visible = false
      end
      @enemy_sprite.visible = false
      @ball_sprite.visible = false
      @actor_sprite.visible = false
      @message.visible = true
      sprite = @actor_sprite
      set_sprite(sprite, mon, [320, 300])
      sprite.mirror = false
      old_name = mon.name
      msg("어라...? " + old_name + "의 모습이...!", false)
      new_bmp = MonGraphics.bitmap(target)
      old_bmp = sprite.bitmap
      for i in 0...40
        sprite.color = Color.new(255, 255, 255, [i * 8, 255].min)
        sprite.bitmap = (i >= 20 and i % (40 - i > 8 ? 6 : 2) < 1) ? new_bmp : old_bmp
        sprite.ox = sprite.bitmap.width / 2
        sprite.oy = sprite.bitmap.height
        update_basic
      end
      mon.evolve!(target)
      sprite.bitmap = new_bmp
      sprite.ox = new_bmp.width / 2
      sprite.oy = new_bmp.height
      for i in 0...20
        sprite.color = Color.new(255, 255, 255, 255 - i * 13)
        update_basic
      end
      sprite.color = Color.new(0, 0, 0, 0)
      $game_party.mon_catch(target)
      MonConfig.play_me(MonConfig::EVOLVE_ME)
      msg("축하합니다! " + j(old_name, "은", "는") + " " + j(mon.data[:name], "으로", "로") + " 진화했다!")
      for mid in mon.moves_at(mon.level)
        try_learn(mon, mid)
      end
      sprite.mirror = true
    end
  end

  #--------------------------------------------------------------------------
  # 종료
  #--------------------------------------------------------------------------
  def finish
    code = { :win => 1, :lose => 2, :escape => 3, :catch => 4 }[@result]
    Mon.set_result(code)
    $game_system.bgm_play($game_temp.map_bgm)
    if @result == :lose
      if @can_lose
        # 패배해도 이벤트 계속: 몬스터 체력만 1 로
        for m in $game_party.monsters
          m.hp = 1 if m.fainted?
        end
      else
        whiteout
        return
      end
    end
    $scene = Scene_Map.new
  end

  def whiteout
    point = MonConfig::WHITEOUT_POINT
    if point == nil
      $scene = Scene_Gameover.new
      return
    end
    Mon.heal
    $game_party.lose_gold($game_party.gold / 2)
    $game_system.map_interpreter.clear if $game_system.map_interpreter.running?
    $game_temp.player_transferring = true
    $game_temp.player_new_map_id    = point[0]
    $game_temp.player_new_x         = point[1]
    $game_temp.player_new_y         = point[2]
    $game_temp.player_new_direction = 2
    $scene = Scene_Map.new
  end
end

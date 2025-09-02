/*jslint browser: true*/
/*global $,jQuery,alert*/
$('.enable-template').on('click', function(){
    $('.popup-intro-box').addClass('d-none');
    $('.popup-intro-box-black').addClass('d-none');
    $('.popup-box').removeClass('d-none');
    $('.close-bubble').removeClass('d-none');
})
$('.close-bubble').on('click', function(){
    $(this).addClass('d-none');
    $('.speech-bubble-icon').addClass('d-none');
    $('.speech-bubble-icon-1').removeClass('d-none');
    $('.speech-bubble').removeClass('d-none');
    $('.speech-bubble-black').removeClass('d-none');
    $('.popup-box').addClass('d-none');
    $('.chat-popup').removeClass('chatbot-expand').removeAttr('style');
    $('.minimize').addClass('d-none');
    $('.maximize').removeClass('d-none');
    $('.ui-resizable-handle').addClass('d-none');
})
$('.speech-bubble-icon').on('click', function(){
    $(this).addClass('d-none');
    $('.speech-bubble-icon').addClass('d-none');
    $('.speech-bubble').addClass('d-none');
    $('.speech-bubble-black').addClass('d-none');
    $('.popup-intro-box').removeClass('d-none');
    $('.popup-intro-box-black').removeClass('d-none');
    $('.close-bubble').addClass('d-none');
})
$('.speech-bubble-icon-1').on('click', function(){
    $(this).addClass('d-none');
    $('.speech-bubble-icon').addClass('d-none');
    $('.speech-bubble').addClass('d-none');
    $('.speech-bubble-black').addClass('d-none');
    $('.popup-box').removeClass('d-none');
    $('.close-bubble').removeClass('d-none');
})

$('.resize-container').on('mouseover', function(){
    $('.nwgrip').removeClass('d-none').removeAttr('style');
    $(this).addClass('d-none');
});
$('.nwgrip').on('mouseout', function(){
    $('.resize-container').removeClass('d-none').removeAttr('style');
    $(this).addClass('d-none');
    });
$('.minimize-icon').on('click', function(){
    $(this).addClass('minimize-deactivate');
    $('#qnimate').css('width',"").addClass('bot-animation');
})
$(document).ready(function(){
    $('[data-toggle="tooltip"]').tooltip(); 
});

$('#qnimate').resizable({
          handles: {
                'nw': '.nwgrip',
          },
          
               minHeight: 586,
               minWidth: 370,
               resize: function( event, ui ) {
                   $('#qnimate').removeClass('bot-animation');
                   $('.minimize-icon').removeClass('minimize-deactivate');
                   var getWidth = $('#qnimate').width();
                   if(getWidth != 368) {
                       $('.minimize-icon').removeClass('minimize-deactivate').fadeIn('3000');
                   } else {
                       $('.minimize-icon').addClass('minimize-deactivate').fadeIn('3000');
                   }
            }
               
      });
      

$('.option-menu').hide();
$('.more-option').click(function(){
    $('.option-menu').toggle();
})
$(document).mouseup(function (e){
	var container = $(".option-menu");
	if (!container.is(e.target) && container.has(e.target).length === 0){
		container.fadeOut();
	}
}); 

$(document).ready(function(){
    $('[data-toggle="tooltip"]').tooltip(); 
});
